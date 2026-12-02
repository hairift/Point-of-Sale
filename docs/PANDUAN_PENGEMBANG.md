# Panduan Pengembang NEXORA

## 1. Prasyarat Pengembangan

- **.NET 8.0 LTS SDK** (`8.0.x`)
- **Git** 2.40+
- Sistem operasi Windows 10/11 x64, Linux x64, atau macOS (Apple Silicon/x64)
- Alat lokal `dotnet-ef` (sudah terdaftar di `.config/dotnet-tools.json`)

## 2. Membangun & Menjalankan dari Kode Sumber

```bash
git clone https://github.com/hairift/Point-of-Sale.git
cd Point-of-Sale
dotnet tool restore
dotnet restore Nexora.sln
dotnet build Nexora.sln
dotnet run --project src/Nexora.Desktop/Nexora.Desktop.csproj
```

## 3. Konvensi Kode dan Penamaan Bahasa Indonesia

Sesuai spesifikasi pengembangan NEXORA:
1. Seluruh entitas domain, properti, nama metode, parameter, variabel lokal, komentar XML (`/// <summary>`), pesan galat, dan dokumentasi wajib menggunakan Bahasa Indonesia yang jelas tanpa singkatan membingungkan (`namaProduk`, `hargaJual`, `jumlahStok`, `HitungTotalTransaksiAsync`).
2. Kontrak antarmuka kerangka kerja eksternal (`IDbContextFactory`, `IFontResolver`, `OnModelCreating`, `BuildAvaloniaApp`) mempertahankan nama baku kerangka kerjanya.
3. Jangan pernah menyimpan nilai uang atau kuantitas menggunakan `float` atau `double`; gunakan `decimal` dan pembantu `KebijakanMoneter`.
4. Jangan menulis logika bisnis di dalam berkas `*.axaml.cs`. Gunakan ViewModel di `Nexora.Desktop/ViewModels/` dan kontrak layanan di `Nexora.Application/Kontrak/`.

## 4. Menambah Migrasi Basis Data EF Core

Setelah mengubah entitas di `Nexora.Domain` atau konfigurasi di `NexoraDbContext.cs`:

```bash
dotnet tool run dotnet-ef migrations add NamaMigrasiBaru --project src/Nexora.Persistence --startup-project src/Nexora.Persistence --output-dir Migrations
```

Aplikasi akan menerapkan migrasi tertunda secara otomatis saat startup melalui `Database.MigrateAsync()`.
