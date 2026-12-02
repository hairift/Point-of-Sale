# Daftar Dependensi Pihak Ketiga dan Kompatibilitas Lisensi

NEXORA dilisensikan di bawah **GNU Affero General Public License v3.0 (GNU AGPL-3.0)**. Seluruh pustaka NuGet pihak ketiga di bawah ini telah diperiksa untuk memastikan kompatibilitas penuh dengan GNU AGPL-3.0 dan tidak menyertakan lisensi berbayar atau pembatasan pendapatan komersial.

| Paket NuGet | Versi | Lisensi | Kompatibilitas AGPL-3.0 | Kegunaan di NEXORA |
|---|---|---|---|---|
| Avalonia & Avalonia.Desktop | 11.3.23 | MIT | Kompatibel | Kerangka kerja desktop lintas platform & XAML |
| Avalonia.Controls.DataGrid | 11.3.13 | MIT | Kompatibel | Tabel data operasional & audit |
| Avalonia.Fonts.Inter | 11.3.23 | MIT / OFL-1.1 | Kompatibel | Tipografi antarmuka terbaca tinggi |
| CommunityToolkit.Mvvm | 8.4.2 | MIT | Kompatibel | ObservableProperty & RelayCommand MVVM |
| LiveChartsCore.SkiaSharpView.Avalonia | 2.2.0 | MIT | Kompatibel | Visualisasi grafik penjualan & laba nyata |
| LucideAvalonia | 1.6.2 | MIT / ISC (Lucide) | Kompatibel | Ikon vektor antarmuka terstandar |
| SkiaSharp | 2.88.9 | MIT | Kompatibel | Pemotongan gambar produk & pembuatan thumbnail |
| Microsoft.EntityFrameworkCore.Sqlite.Core | 8.0.34 | MIT | Kompatibel | ORM SQLite luring dan migrasi skema |
| Microsoft.Data.Sqlite.Core | 8.0.34 | MIT | Kompatibel | Driver ADO.NET SQLite terenkripsi |
| SQLitePCLRaw.bundle_e_sqlcipher | 2.1.11 | Apache-2.0 / BSD | Kompatibel | Mesin SQLCipher AES-256 at-rest |
| Microsoft.Extensions.Hosting | 8.0.1 | MIT | Kompatibel | Dependency Injection & siklus hidup host |
| Serilog.Extensions.Hosting / Sinks | 9.0.0 / 6.0.0 | Apache-2.0 | Kompatibel | Logging terstruktur luring ke berkas lokal |
| FluentValidation | 12.2.0 | Apache-2.0 | Kompatibel | Validasi entitas dan masukan bisnis |
| ClosedXML | 0.105.1 | MIT | Kompatibel | Ekspor laporan Excel (.xlsx) |
| PDFsharp | 6.2.4 | MIT | Kompatibel | Generator dokumen laporan & struk PDF |
| System.IO.Ports | 8.0.0 | MIT | Kompatibel | Komunikasi port serial RS-232 scanner/timbangan |
| System.Security.Cryptography.ProtectedData | 8.0.0 | MIT | Kompatibel | Perlindungan kunci lokal DPAPI Windows |
| xUnit & Avalonia.Headless.XUnit | 2.9.3 / 11.3.23 | Apache-2.0 / MIT | Kompatibel | Pengujian unit, integrasi, dan UI headless |

Catatan kepatuhan: Paket PDF komersial/dual-license dengan batas pendapatan tahunan (seperti QuestPDF Community atau PDFsharp 6.5+) secara sadar **tidak** digunakan demi menjaga kemurnian lisensi sumber terbuka GNU AGPL-3.0.
