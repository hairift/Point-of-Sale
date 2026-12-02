# Panduan Instalasi & Persiapan Produksi NEXORA

Dokumen ini menjelaskan cara paling mudah untuk memasang dan menjalankan **NEXORA Point of Sale** di berbagai sistem operasi desktop (**Windows**, **Linux**, dan **macOS**) tanpa harus memahami struktur file `.dll` atau kode sumber.

---

## 1. Kebutuhan Sistem Minimum

| Komponen | Spesifikasi Minimum |
|---|---|
| Sistem Operasi | Windows 10/11 (64-bit x64 atau ARM64), Linux 64-bit (Ubuntu 22.04+, Debian 12+, Fedora, Arch), atau macOS 12+ (Apple Silicon M1-M4 / Intel) |
| Prosesor | Dual-core x64 / ARM64 2.0 GHz |
| Memori (RAM) | 4 GB (disarankan 8 GB untuk katalog besar dengan gambar produk) |
| Penyimpanan | 300 MB ruang kosong + cadangan pertumbuhan basis data toko |
| Koneksi Internet | Tidak diperlukan setelah pengunduhan selesai (luring penuh / offline-first) |

---

## 2. Pilih Paket Pemasang Sesuai Sistem Operasi (Tinggal Klik)

Unduh paket resmi pada halaman **Releases** repositori GitHub `https://github.com/hairift/Point-of-Sale/releases`:

| Sistem Operasi | Berkas yang Diunduh | Bentuk Pemasang |
|---|---|---|
| **Windows 10 / 11 (Umum / Intel / AMD)** | `Nexora-Setup-v1.1.0-win-x64.exe` | Wizard Setup klik-klik (otomatis buat pintasan Desktop & Menu Mulai + Uninstaller) |
| **Windows ARM64 (Snapdragon)** | `Nexora-Setup-v1.1.0-win-arm64.exe` | Wizard Setup klik-klik ARM64 |
| **Linux Ubuntu / Debian / Mint / Pop!_OS** | `nexora_1.1.0_amd64.deb` (atau `arm64.deb`) | Paket `.deb` standar Linux |
| **Linux Semua Distro (Fedora, Arch, dll.)** | `Nexora-v1.1.0-linux-x64.AppImage` | Aplikasi tunggal portabel klik-dua-kali |
| **macOS Apple Silicon (M1 / M2 / M3 / M4)** | `Nexora-v1.1.0-macOS-arm64.dmg` | Disk image macOS (`NEXORA.app` seret ke `Applications`) |
| **macOS Intel** | `Nexora-v1.1.0-macOS-x64.dmg` | Disk image macOS Intel (`NEXORA.app` seret ke `Applications`) |

Catatan: paket portabel `.zip` (Windows) dan `.tar.gz` (Linux) juga tetap disediakan bagi administrator IT yang ingin menyebarkan aplikasi tanpa wizard.

---

## 3. Cara Instalasi Langkah demi Langkah

### A. Windows 10 / 11 (Direkomendasikan Memakai File `.exe`, Bukan `.zip`)

1. Unduh berkas **`Nexora-Setup-v1.1.0-win-x64.exe`** (ukuran tunggal, tidak perlu mengekstrak apa pun).
2. Klik dua kali berkas `.exe` tersebut.
   - Jika muncul jendela biru *Windows protected your PC* (Windows Defender SmartScreen) karena rilis sumber terbuka belum menandatangani sertifikat berbayar, klik **More info** lalu klik **Run anyway**.
3. Pada layar **Pilih Mode Pemasangan**:
   - Pilih **Install for me only** jika memakai akun kasir biasa (tidak membutuhkan kata sandi Administrator), atau **Install for all users** untuk dipasang di `C:\Program Files\NEXORA`.
4. Klik **Lanjut** pada halaman sambutan.
5. Baca ringkasan **Perjanjian Lisensi Sumber Terbuka (GNU AGPL-3.0)** lalu pilih **Saya menyetujui persyaratan lisensi GNU AGPL-3.0**, kemudian klik **Lanjut**.
6. Baca informasi akun awal, tentukan folder tujuan, pastikan **Buat pintasan di Desktop** tercentang, lalu klik **Pasang**.
7. Setelah selesai, biarkan **Jalankan NEXORA Point of Sale sekarang** tercentang dan klik **Selesai**.
8. Di kemudian hari, aplikasi cukup dibuka dari ikon **NEXORA Point of Sale** di Desktop atau Menu Mulai, dan dapat dicopot kapan saja lewat **Settings -> Apps -> Installed apps**.

**Alternatif jika sudah terlanjur mengunduh ZIP portabel:** ekstrak isi ZIP ke sebuah folder, klik kanan berkas **`Install-Nexora.ps1`** -> **Run with PowerShell**, ketik `y` untuk menyetujui lisensi GNU AGPL-3.0, maka pintasan Desktop dan Menu Mulai akan dibuat otomatis.

---

### B. Linux (Ubuntu, Debian, Mint, Fedora, Arch, Raspberry Pi 64-bit)

#### Opsi 1: Paket `.deb` (Ubuntu, Debian, Linux Mint, Zorin, Pop!_OS)
1. Unduh `nexora_1.1.0_amd64.deb` (atau `nexora_1.1.0_arm64.deb` untuk perangkat ARM64).
2. Klik dua kali berkas `.deb` melalui App Center / Software Install / GDebi, **atau** buka terminal di folder Unduhan lalu jalankan:
   ```bash
   sudo apt update
   sudo apt install ./nexora_1.1.0_amd64.deb
   ```
3. Buka **NEXORA Point of Sale** langsung dari menu aplikasi desktop atau jalankan `nexora` di terminal.

#### Opsi 2: `.AppImage` (Semua Distro Linux Tanpa Instalasi)
1. Unduh `Nexora-v1.1.0-linux-x64.AppImage`.
2. Klik kanan berkas -> **Properties -> Permissions** -> aktifkan **Allow executing file as program** (atau lewat terminal `chmod +x Nexora-v1.1.0-linux-x64.AppImage`).
3. Klik dua kali berkas `.AppImage` tersebut untuk langsung menjalankan kasir.

#### Opsi 3: Paket `.tar.gz` + Pemasang Otomatis (Tanpa Hak Root / Sudo)
1. Ekstrak `Nexora-Installer-v1.1.0-linux-x64.tar.gz`.
2. Jalankan `./install-nexora.sh` di terminal. Aplikasi terpasang ke `~/.local/opt/nexora` beserta ikon Desktop dan entri menu aplikasi. Untuk mencopot, jalankan `./uninstall-nexora.sh`.

---

### C. macOS (Apple Silicon M1-M4 & Intel)

1. Unduh `Nexora-v1.1.0-macOS-arm64.dmg` (Mac seri M1 ke atas) atau `Nexora-v1.1.0-macOS-x64.dmg` (Mac Intel).
2. Klik dua kali berkas `.dmg`, lalu seret **NEXORA.app** ke pintasan folder **Applications** di dalam jendela DMG.
3. Pada peluncuran pertama, karena rilis komunitas sumber terbuka tidak berlangganan Apple Developer Notarization berbayar, macOS Gatekeeper dapat menahan aplikasi:
   - Cara 1: Klik kanan **NEXORA.app** di folder `Applications` -> pilih **Open** -> klik **Open**.
   - Cara 2: Buka **System Settings -> Privacy & Security** -> tekan **Open Anyway** pada pesan NEXORA.
   - Cara 3: Jalankan **`Buka_Terminal_Jika_Diblokir_Gatekeeper.command`** yang disertakan di dalam `.dmg` untuk membersihkan atribut karantina unduhan secara langsung.

---

## 4. Menyiapkan Aplikasi Menuju Operasional Produksi Toko

Saat NEXORA dijalankan pertama kali, basis data terenkripsi lokal dibuat otomatis dengan profil toko contoh dan dua akun awal:

- **Pemilik (Akses Penuh)** : ID `OWNER01` | PIN bawaan `123456`
- **Kasir Utama** : ID `KASIR01` | PIN bawaan `112233`

Urutan langkah wajib sebelum dipakai melayani pelanggan nyata di kasir:

1. **Masuk sebagai `OWNER01`** lalu segera ubah PIN bawaan `OWNER01` dan `KASIR01` melalui menu **Pengaturan**.
2. **Atur Profil Bisnis & Pajak** (nama toko, alamat struk, NPWP jika ada, persentase PPN/pajak, serta templat industri usaha Anda) pada **Pengaturan / Multi-Bisnis**.
3. **Konfigurasi Perangkat Keras Kasir** di menu **Pusat Hardware**:
   - Sambungkan printer struk termal ESC/POS (58mm/80mm) dan jalankan **Uji Cetak Struk**.
   - Aktifkan pembukaan laci kasir (`ESC p`) bila laci tersambung ke printer/serial.
   - Uji pemindai Barcode USB HID dengan memindai produk uji.
4. **Siapkan Katalog & Stok Awal**: masukkan produk asli, metode penilaian HPP (FIFO atau Rata-Rata Tertimbang), stok awal gudang, dan meja/antrean KDS (khusus restoran/kafe).
5. **Buka Shift Kasir** pada modul **Shift & Kas** disertai nominal modal awal laci sebelum transaksi harian dimulai.
6. **Jadwalkan Cadangan Lokal**: pada modul **Pengaturan & Backup**, buat cadangan terenkripsi `.nxbackup` ke flashdisk/drive terpisah setiap akhir tutup toko.

---

## 5. Lokasi Penyimpanan Data Lokal per Sistem Operasi

Aplikasi tidak menulis data transaksi di folder instalasi sistem (`Program Files` atau `/opt`), sehingga data aman saat pembaruan versi:

- **Windows**: `%LOCALAPPDATA%\NEXORA\`
- **Linux**: `~/.local/share/NEXORA/`
- **macOS**: `~/.local/share/NEXORA/`

Isi direktori tersebut:
- Basis data SQLCipher AES-256: `Data/nexora.db`
- Kunci proteksi lokal (`DPAPI` di Windows): `Keamanan/kunci_sqlcipher.dpapi`
- Konfigurasi terminal & tema: `Konfigurasi/terminal_lokal.json`
- Gambar produk terproses: `Media/`
- Log operasional Serilog: `Log/nexora-*.log`

---

## 6. Membangun Paket Installer Sendiri dari Kode Sumber

Prasyarat pengembang: **.NET 8.0 SDK** (ditambah **Inno Setup 6** pada Windows untuk membuat `.exe`).

- **Windows (menghasilkan Setup `.exe`, ZIP portabel, serta arsip staging Linux/macOS)**:
  ```powershell
  .\installer\build-all.ps1 -Version 1.1.0
  ```
  Untuk membangun Setup `.exe` Windows x64 saja:
  ```powershell
  .\installer\build-all.ps1 -Version 1.1.0 -Targets win-x64
  ```
- **Linux (menghasilkan `.deb` dan `.AppImage`)**:
  ```bash
  dotnet publish src/Nexora.Desktop/Nexora.Desktop.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=false -o ./publish/linux-x64
  ./installer/linux/build-deb.sh 1.1.0 amd64 ./publish/linux-x64 ./dist
  ./installer/linux/build-appimage.sh 1.1.0 x86_64 ./publish/linux-x64 ./dist
  ```
- **macOS (menghasilkan `.dmg` dengan penandatanganan ad-hoc Apple Silicon/Intel)**:
  ```bash
  dotnet publish src/Nexora.Desktop/Nexora.Desktop.csproj -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=false -o ./publish/osx-arm64
  ./installer/macos/build-dmg.sh 1.1.0 arm64 ./publish/osx-arm64 ./dist
  ```
