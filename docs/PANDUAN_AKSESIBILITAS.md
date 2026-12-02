# Panduan Aksesibilitas NEXORA (WCAG 2.2 AA)

Aksesibilitas dirancang sejak awal agar NEXORA nyaman dipakai oleh kasir dengan berbagai kondisi penglihatan, preferensi pencahayaan, dan penggunaan tanpa tetikus (*keyboard-only*).

## 1. Fitur Aksesibilitas yang Tersedia

1. **Tiga Mode Tampilan Teruji Kontras**:
   - **Tema Terang**: Latar kanvas *Soft Ivory* (`#F5F4F0`) dan teks *Deep Slate* (`#172B3A`, rasio kontras 13.22:1) serta tombol *Muted Teal* (`#527C78`, rasio kontras 4.65:1 dengan teks putih `#FFFFFF`).
   - **Tema Gelap**: Latar `#111E28` dengan teks `#F5F4F0` (rasio kontras 15.39:1) untuk shift malam atau kafe redup cahaya.
   - **Mode Kontras Tinggi**: Latar hitam pekat (`#000000`), teks putih (`#FFFFFF`), garis tepi 2px, serta aksen kuning tegas (`#FFD166`).
2. **Skala Ukuran Huruf Dinamis (`SkalaFont`)**: Tersedia pilihan `0.90x`, `1.00x`, `1.15x`, hingga `1.30x` (Mode Teks Besar) pada **Pengaturan & Backup** yang langsung memperbarui sumber daya ukuran font antarmuka.
3. **Mode Kurangi Animasi (`KurangiAnimasi`)**: Meniadakan transisi non-esensial bagi pengguna sensitif gerakan.
4. **Indikator Non-Warna**: Seluruh status (sukses, peringatan, stok menipis, bahaya, void) selalu memadukan teks eksplisit dan ikon vektor sehingga tidak bergantung pada warna semata.
5. **Target Sentuh Ergonomis**: Tombol aksi primer, sekunder, dan item navigasi memiliki tinggi minimal `44px` agar nyaman di layar sentuh kasir maupun penunjukan cepat.
6. **Navigasi Keyboard Penuh & Pembaca Layar**:
   - Seluruh tombol ikon dan kolom masukan menyertakan `AutomationProperties.Name` untuk pembaca layar (*screen reader*).
   - Indikator fokus berketebalan 2px berdaya kontras tinggi (`:focus-visible`).

## 2. Daftar Pintasan Keyboard Terminal

| Pintasan | Aksi |
|---|---|
| `F2` | Berpindah cepat ke halaman Kasir POS |
| `F4` | Menyelesaikan pembayaran dan mencetak struk pada Kasir POS |
| `F8` | Memarkir transaksi keranjang aktif beserta reservasi stok |
| `F9` | Mengirim sinyal buka laci kasir (tercatat di audit dan log perangkat) |
| `Ctrl + L` | Mengunci terminal ke layar autentikasi PIN kasir |
| `Esc` | Menutup dialog modal pratinjau struk atau pemilih varian |
| `Enter` | Memproses kode pada kolom pemindai Barcode/SKU/PLU |
| `Tab` / `Shift + Tab` | Berpindah fokus antarkontrol secara berurutan |
