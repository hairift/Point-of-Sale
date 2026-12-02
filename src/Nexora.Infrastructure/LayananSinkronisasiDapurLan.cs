using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nexora.Application.Kontrak;
using Nexora.Application.Model;
using Nexora.Domain.Entitas;
using Nexora.Domain.Enum;
using Nexora.Persistence;

namespace Nexora.Infrastructure;

/// <summary>
/// Layanan sinkronisasi Kitchen Display System (KDS) berbasis TCP LAN lokal tanpa koneksi internet.
/// Mendukung kotak keluar persisten, idempoten pencegah duplikasi, retry, dan deteksi konflik versi.
/// </summary>
public sealed class LayananSinkronisasiDapurLan : ISinkronisasiDapurLan, IAsyncDisposable
{
    private readonly IDbContextFactory<NexoraDbContext> _pabrikDb;
    private readonly ILogger<LayananSinkronisasiDapurLan> _logger;
    private TcpListener? _listener;
    private CancellationTokenSource? _ctsServer;
    private Task? _tugasTerima;

    public bool SedangBerjalan => _listener is not null;
    public int PortAktif { get; private set; }
    public event EventHandler<PesananDapur>? PesananDiterimaDariLan;

    public LayananSinkronisasiDapurLan(
        IDbContextFactory<NexoraDbContext> pabrikDb,
        ILogger<LayananSinkronisasiDapurLan> logger)
    {
        _pabrikDb = pabrikDb;
        _logger = logger;
    }

    public Task MulaiServerAsync(int port, CancellationToken cancellationToken = default)
    {
        if (SedangBerjalan) return Task.CompletedTask;

        _ctsServer = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _listener = new TcpListener(IPAddress.Any, port);
        _listener.Start();
        PortAktif = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _tugasTerima = Task.Run(() => LoopTerimaKoneksiAsync(_ctsServer.Token), _ctsServer.Token);
        _logger.LogInformation("Server sinkronisasi dapur LAN berjalan pada port {Port}.", PortAktif);
        return Task.CompletedTask;
    }

    public async Task HentikanServerAsync()
    {
        if (_ctsServer is not null)
        {
            await _ctsServer.CancelAsync();
            _ctsServer.Dispose();
            _ctsServer = null;
        }
        _listener?.Stop();
        _listener = null;
        if (_tugasTerima is not null)
        {
            try { await _tugasTerima; } catch { /* pembatalan normal */ }
            _tugasTerima = null;
        }
        PortAktif = 0;
    }

    public async Task AntrekanDanKirimPesananAsync(
        Guid profilBisnisId,
        PesananDapur pesanan,
        IReadOnlyList<string> alamatTujuanLan,
        CancellationToken cancellationToken = default)
    {
        var amplop = new AmplopPesanLan(
            Guid.NewGuid().ToString("N"),
            profilBisnisId,
            pesanan.Id,
            pesanan.NomorTiketDapur,
            pesanan.NomorFaktur,
            pesanan.LabelMejaAtauPelanggan,
            pesanan.JenisLayanan,
            pesanan.StasiunTujuan,
            pesanan.Status,
            pesanan.VersiSinkronisasi,
            pesanan.DaftarItem.Select(i => new ItemAmplopLan(i.NamaItem, i.Kuantitas, i.CatatanPersiapan)).ToList());

        var payloadJson = JsonSerializer.Serialize(amplop);
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        db.PesanSinkronisasiLan.Add(new PesanSinkronisasiLan
        {
            ProfilBisnisId = profilBisnisId,
            IdPesanUnik = amplop.IdPesanUnik,
            Arah = "Keluar",
            Topik = "KDS_PESANAN",
            PayloadJson = payloadJson,
            VersiDokumen = pesanan.VersiSinkronisasi,
            PercobaanBerikutnyaUtc = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        await ProsesAntreanKeluarAsync(profilBisnisId, alamatTujuanLan, cancellationToken);
    }

    public async Task<HasilSinkronisasiLan> ProsesAntreanKeluarAsync(
        Guid profilBisnisId,
        IReadOnlyList<string> alamatTujuanLan,
        CancellationToken cancellationToken = default)
    {
        if (alamatTujuanLan.Count == 0)
        {
            return new HasilSinkronisasiLan(0, 0, "Tidak ada alamat terminal KDS LAN tujuan yang dikonfigurasi.");
        }

        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var sekarangUtc = DateTimeOffset.UtcNow;
        var antrean = await db.PesanSinkronisasiLan
            .Where(m => m.ProfilBisnisId == profilBisnisId &&
                        m.Arah == "Keluar" &&
                        !m.SudahTerkirimAtauDiproses &&
                        (m.PercobaanBerikutnyaUtc == null || m.PercobaanBerikutnyaUtc <= sekarangUtc))
            .OrderBy(m => m.DibuatPadaUtc)
            .Take(50)
            .ToListAsync(cancellationToken);

        var terkirim = 0;
        var gagal = 0;

        foreach (var pesan in antrean)
        {
            var semuaTujuanBerhasil = true;
            string? galatTerakhir = null;

            foreach (var alamat in alamatTujuanLan)
            {
                var ok = await KirimBingkaiTcpAsync(alamat, pesan.PayloadJson, cancellationToken);
                if (!ok.Berhasil)
                {
                    semuaTujuanBerhasil = false;
                    galatTerakhir = ok.Pesan;
                }
            }

            pesan.JumlahPercobaan += 1;
            if (semuaTujuanBerhasil)
            {
                pesan.SudahTerkirimAtauDiproses = true;
                pesan.PesanKesalahanTerakhir = null;
                terkirim += 1;
            }
            else
            {
                gagal += 1;
                pesan.PesanKesalahanTerakhir = galatTerakhir;
                var jedaDetik = Math.Min(300, (int)Math.Pow(2, Math.Min(7, pesan.JumlahPercobaan)));
                pesan.PercobaanBerikutnyaUtc = DateTimeOffset.UtcNow.AddSeconds(jedaDetik);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return new HasilSinkronisasiLan(terkirim, gagal, $"Terkirim {terkirim} pesan KDS, tertunda {gagal} pesan.");
    }

    public async Task<bool> ProsesPesanMasukIdempotenAsync(
        Guid profilBisnisId,
        string idPesanUnik,
        string payloadJson,
        int versiDokumen,
        CancellationToken cancellationToken = default)
    {
        await using var db = await _pabrikDb.CreateDbContextAsync(cancellationToken);
        var duplikat = await db.PesanSinkronisasiLan.AsNoTracking()
            .AnyAsync(m => m.ProfilBisnisId == profilBisnisId && m.IdPesanUnik == idPesanUnik, cancellationToken);
        if (duplikat)
        {
            // Perlindungan duplikat: abaikan pesan yang sudah pernah diterima
            return false;
        }

        var amplop = JsonSerializer.Deserialize<AmplopPesanLan>(payloadJson);
        if (amplop is null) return false;

        var existing = await db.PesananDapur.Include(p => p.DaftarItem)
            .FirstOrDefaultAsync(p => p.Id == amplop.PesananDapurId && p.ProfilBisnisId == profilBisnisId, cancellationToken);

        var adaKonflik = false;
        if (existing is null)
        {
            existing = new PesananDapur
            {
                Id = amplop.PesananDapurId,
                ProfilBisnisId = profilBisnisId,
                NomorTiketDapur = amplop.NomorTiketDapur,
                TransaksiPenjualanId = Guid.Empty,
                NomorFaktur = amplop.NomorFaktur,
                LabelMejaAtauPelanggan = amplop.LabelMejaAtauPelanggan,
                JenisLayanan = amplop.JenisLayanan,
                StasiunTujuan = amplop.StasiunTujuan,
                Status = amplop.Status,
                VersiSinkronisasi = amplop.VersiSinkronisasi
            };
            foreach (var it in amplop.DaftarItem)
            {
                existing.DaftarItem.Add(new ItemPesananDapur
                {
                    ProfilBisnisId = profilBisnisId,
                    PesananDapurId = existing.Id,
                    NamaItem = it.NamaItem,
                    Kuantitas = it.Kuantitas,
                    CatatanPersiapan = it.CatatanPersiapan
                });
            }
            db.PesananDapur.Add(existing);
        }
        else if (versiDokumen < existing.VersiSinkronisasi)
        {
            adaKonflik = true;
        }
        else
        {
            existing.Status = amplop.Status;
            existing.VersiSinkronisasi = versiDokumen;
        }

        db.PesanSinkronisasiLan.Add(new PesanSinkronisasiLan
        {
            ProfilBisnisId = profilBisnisId,
            IdPesanUnik = idPesanUnik,
            Arah = "Masuk",
            Topik = "KDS_PESANAN",
            PayloadJson = payloadJson,
            VersiDokumen = versiDokumen,
            SudahTerkirimAtauDiproses = !adaKonflik,
            TerjadiKonflik = adaKonflik,
            PesanKesalahanTerakhir = adaKonflik ? "Konflik versi dokumen lebih lama dari status lokal." : null
        });

        await db.SaveChangesAsync(cancellationToken);

        if (!adaKonflik)
        {
            PesananDiterimaDariLan?.Invoke(this, existing);
        }
        return !adaKonflik;
    }

    private async Task LoopTerimaKoneksiAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && _listener is not null)
        {
            try
            {
                var client = await _listener.AcceptTcpClientAsync(ct);
                _ = Task.Run(async () =>
                {
                    using (client)
                    await using (var stream = client.GetStream())
                    using (var reader = new StreamReader(stream, Encoding.UTF8))
                    await using (var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true })
                    {
                        var baris = await reader.ReadLineAsync(ct);
                        if (!string.IsNullOrWhiteSpace(baris))
                        {
                            var amplop = JsonSerializer.Deserialize<AmplopPesanLan>(baris);
                            if (amplop is not null)
                            {
                                await ProsesPesanMasukIdempotenAsync(amplop.ProfilBisnisId, amplop.IdPesanUnik, baris, amplop.VersiSinkronisasi, ct);
                                await writer.WriteLineAsync("ACK");
                            }
                        }
                    }
                }, ct);
            }
            catch (OperationCanceledException) { break; }
            catch (ObjectDisposedException) { break; }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Kesalahan sementara saat menerima paket sinkronisasi LAN.");
            }
        }
    }

    private static async Task<(bool Berhasil, string Pesan)> KirimBingkaiTcpAsync(string alamatHostPort, string jsonPayload, CancellationToken ct)
    {
        var bagian = alamatHostPort.Trim().Split(':', 2);
        var host = bagian[0];
        var port = bagian.Length == 2 && int.TryParse(bagian[1], out var p) ? p : 48120;

        try
        {
            using var tcp = new TcpClient();
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(3));
            await tcp.ConnectAsync(host, port, cts.Token);

            await using var stream = tcp.GetStream();
            await using var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
            using var reader = new StreamReader(stream, Encoding.UTF8);

            await writer.WriteLineAsync(jsonPayload.Replace("\r", "").Replace("\n", " "));
            var ack = await reader.ReadLineAsync(cts.Token);
            return string.Equals(ack, "ACK", StringComparison.Ordinal)
                ? (true, "ACK")
                : (false, $"Respons LAN tidak terduga: '{ack}'");
        }
        catch (Exception ex)
        {
            return (false, $"Gagal terhubung ke {host}:{port} ({ex.Message})");
        }
    }

    public async ValueTask DisposeAsync()
    {
        await HentikanServerAsync();
    }

    private sealed record ItemAmplopLan(string NamaItem, decimal Kuantitas, string? CatatanPersiapan);
    private sealed record AmplopPesanLan(
        string IdPesanUnik,
        Guid ProfilBisnisId,
        Guid PesananDapurId,
        string NomorTiketDapur,
        string NomorFaktur,
        string? LabelMejaAtauPelanggan,
        JenisLayananOrder JenisLayanan,
        string StasiunTujuan,
        StatusPesananDapur Status,
        int VersiSinkronisasi,
        List<ItemAmplopLan> DaftarItem);
}
