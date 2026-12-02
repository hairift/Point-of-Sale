# Arsitektur Sistem NEXORA

NEXORA dibangun menggunakan pendekatan **Clean Architecture** dan **Dependency Inversion** di atas **.NET 8 LTS** dan **Avalonia UI 11.3** dengan pola MVVM (**CommunityToolkit.Mvvm**). Seluruh aturan bisnis dan perhitungan moneter berada di luar lapisan antarmuka pengguna (UI).

## 1. Struktur Proyek Modular

```mermaid
flowchart TD
    Desktop["Nexora.Desktop (Avalonia UI, Views, ViewModels)"]
    Infra["Nexora.Infrastructure (Media SkiaSharp, Sinkronisasi LAN, DI Host)"]
    App["Nexora.Application (Kontrak Layanan, DTO, Validator FluentValidation)"]
    Domain["Nexora.Domain (Entitas, Enum, KebijakanMoneter, PengecualianDomain)"]
    Persist["Nexora.Persistence (EF Core, SQLCipher WAL, Transaksi Atomik)"]
    Sec["Nexora.Security (PBKDF2-SHA512, RBAC, DPAPI, AES-256-GCM)"]
    Hw["Nexora.Hardware (ESC/POS, WinSpool RAW, Serial COM, HID Wedge)"]
    Rep["Nexora.Reporting (CSV, Excel ClosedXML, PDFsharp, Template Struk)"]

    Desktop --> Infra
    Desktop --> App
    Desktop --> Domain
    Infra --> Persist
    Infra --> Hw
    Infra --> Rep
    Infra --> Sec
    Persist --> App
    Persist --> Sec
    Hw --> Persist
    Rep --> Persist
    App --> Domain
```

## 2. Tanggung Jawab Setiap Modul

| Proyek | Peran Utama |
|---|---|
| `Nexora.Domain` | Entitas domain berbahasa Indonesia, `KebijakanMoneter` berbasis `decimal`, enum hak akses dan industri, serta pengecualian domain terstruktur. Tidak memiliki dependensi kerangka kerja eksternal. |
| `Nexora.Application` | Antarmuka kontrak seluruh layanan (`ILayananCheckout`, `ILayananInventori`, `ILayananKasir`, `ILayananRadarAnomali`, `ILayananHardware`, dll.), DTO record, dan validator `FluentValidation`. |
| `Nexora.Security` | Hashing PIN `PBKDF2-SHA512` (120.000 iterasi), verifikasi waktu-konstan, evaluasi izin RBAC (`HakAkses`), manajemen kunci DPAPI Windows untuk SQLCipher, enkripsi cadangan `AES-256-GCM`, serta proteksi *path traversal*. |
| `Nexora.Persistence` | Konteks `NexoraDbContext`, migrasi skema EF Core, konverter presisi `KonverterDesimalTitikTetap` dan `KonverterDateTimeOffsetUtcTicks`, koneksi `SQLCipher` dengan mode `WAL` dan `PRAGMA foreign_keys = ON`, transaksi atomik checkout dan inventori, serta layanan backup/restore. |
| `Nexora.Hardware` | Adaptor protokol perangkat keras POS: pembangun biner `ProtokolEscPos` (58mm/80mm, kick laci `ESC p`, ZPL, layar tiang 2x20), `SpoolerRawWindows` (`winspool.drv`), port serial `System.IO.Ports`, dan pengurai pemindai HID serta timbangan digital. |
| `Nexora.Reporting` | Agregasi laporan keuangan, HPP aktual, rekonsiliasi pembayaran, performa kasir, valuasi FIFO vs Rata-Rata Tertimbang, render teks struk kustom, serta ekspor CSV, Excel (`.xlsx`), dan PDF. |
| `Nexora.Infrastructure` | Pemrosesan gambar produk berbasis `SkiaSharp` (validasi *magic-byte*, pemotongan, *thumbnail* 256x256, *cache* memori), server/klien TCP sinkronisasi KDS LAN luring (`LayananSinkronisasiDapurLan`), konfigurasi terminal JSON lokal, dan registrasi DI terpusat. |
| `Nexora.Desktop` | Antarmuka desktop Avalonia UI terpisah ke dalam 9 ViewModel dan 9 layar terfokus tanpa logika bisnis di code-behind XAML. |

## 3. Prinsip Luring-Pertama dan Sinkronisasi LAN

- Semua operasi kasir, inventori, akuntansi, CRM, radar anomali, dan pencadangan berjalan 100% di penyimpanan lokal SQLCipher terenkripsi tanpa layanan cloud.
- Modul **Sinkronisasi Dapur LAN** (`LayananSinkronisasiDapurLan`) berkomunikasi langsung antar terminal di jaringan lokal melalui TCP dengan kotak keluar persisten (`PesanSinkronisasiLan`), kunci unik `IdPesanUnik` pencegah duplikasi, deteksi konflik versi, dan pengulangan otomatis ketika terminal dapur terputus sementara.
