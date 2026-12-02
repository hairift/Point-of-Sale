# Panduan Integrasi Perangkat Keras NEXORA

NEXORA menyediakan **Pusat Integrasi Perangkat Keras** berbasis adaptor protokol terbuka. NEXORA **tidak** mengklaim kompatibilitas universal otomatis untuk seluruh perangkat di pasaran; gunakan profil kompatibilitas yang terdokumentasi di bawah ini dan lakukan uji langsung sebelum pemakaian produksi.

## 1. Matriks Profil Kompatibilitas

| Kategori Perangkat | Kode Profil | Protokol & Jalur Koneksi | Catatan Dukungan |
|---|---|---|---|
| Printer Termal 80mm | `ESC_POS_80_TCP` | TCP Port 9100 (`IP:9100`) | Printer jaringan standar ESC/POS (mis. Epson TM-T82/T88, Star, Xprinter). |
| Printer Termal 80mm / 58mm | `ESC_POS_80_SPOOLER` / `ESC_POS_58_SPOOLER` | Windows Raw Spooler (`Nama Printer`) / Serial `COMx` | Mengirim stream biner mentah `RAW` lewat `winspool.drv` tanpa merender ulang driver GDI. |
| Laci Kasir RJ-11 | `DRAWER_PRINTER_RJ11` | Pulsa `ESC p` melalui Printer Termal | Mengirim sinyal pin-2/pin-5 segera setelah pembayaran tunai atau lewat tombol **Buka Laci** berotorisasi. |
| Laci Kasir Serial / USB | `DRAWER_SERIAL_COM` / `DRAWER_USB_HID` | Port Serial `COMx` / Virtual COM | Membuka laci melalui komunikasi serial 9600 bps. |
| Pemindai Barcode / QR | `SCANNER_HID_WEDGE` / `SCANNER_QR_HID` | USB HID Keyboard Wedge (`Enter`) | Bekerja langsung pada kotak pindai Kasir POS maupun uji HID di Pusat Perangkat Keras. |
| Pemindai Barcode Serial | `SCANNER_SERIAL_RS232` | Port Serial `COMx` (RS-232) | Terdeteksi melalui enumerasi port serial OS. |
| Timbangan Digital | `SCALE_SERIAL_CAS` | Port Serial `COMx` | Mengurai bingkai keluaran standar timbangan `kg`, `g`, dan `lb` (seperti protokol CAS / Toledo). |
| Pembaca RFID / NFC | `RFID_NFC_READER` | HID Emulation / PC-SC Profile | Membaca UID kartu anggota atau otorisasi kasir. |
| Layar Tiang Pelanggan | `POLE_DISPLAY_ESC` | Serial ESC/POS 2x20 karakter | Mengirim ringkasan baris atas/bawah 20 karakter. |
| Printer Label | `LABEL_ZPL_TCP` | ZPL (TCP / WinSpool RAW) | Mencetak label SKU, harga, dan barcode 1D. |
| Layar Sekunder | `SECONDARY_DISPLAY` | Monitor Kedua OS (Avalonia Screens) | Mendukung penayangan ringkasan belanja pada layar kedua yang tersambung ke komputer kasir. |
| Pembaca Sidik Jari | `FINGERPRINT_WBF` | Profil SDK Lokal / WBF | Memerlukan driver vendor terpasang di sistem operasi agar adaptor dapat melakukan verifikasi lokal. |

## 2. Langkah Pengujian & Pemecahan Masalah

1. Buka menu **Perangkat Keras -> Pindai Port & Printer Lokal** untuk mendeteksi port `COM` dan antrean printer Windows yang terpasang.
2. Pilih profil kompatibilitas yang sesuai, isi jalur koneksi (contoh: `192.168.1.50:9100`, `COM3`, nama printer Windows, atau `FILE:uji_struk.bin` untuk uji simpan biner lokal).
3. Tekan **Uji Cetak Struk** atau **Uji Buka Laci**. Seluruh hasil dan pesan galat driver tercatat di tabel **Log Aktivitas Perangkat Keras**.
4. Jika koneksi TCP gagal, pastikan alamat IP printer statis berada di subnet LAN yang sama dan port `9100` tidak diblokir firewall lokal.
