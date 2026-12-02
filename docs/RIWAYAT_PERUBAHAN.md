# Riwayat Perubahan Proyek NEXORA

Seluruh perubahan fungsionalitas, skema basis data, keamanan, dan dokumentasi dicatat secara berurutan di dokumen ini serta di `CHANGELOG.md` pada akar repositori.

## Versi 1.1.0 (2 Desember 2026)

- Penambahan sistem pemaketan dan pemasang siap klik lintas sistem operasi: Setup `.exe` Inno Setup untuk Windows (`win-x64` & `win-arm64`), paket `.deb` & `.AppImage` & `.tar.gz` untuk Linux (`amd64`/`arm64`), serta bundel `.app` & `.dmg` untuk macOS (`arm64` Apple Silicon & `x64` Intel).
- Penyematan ikon multi-platform resmi NEXORA pada berkas biner desktop dan pintasan sistem operasi, serta pembaruan `ResolverFontPdfNexora` untuk kompatibilitas font PDF di Linux dan macOS.
- Penambahan alur CI & Rilis otomatis multi-OS melalui GitHub Actions (`.github/workflows/ci-release.yml`) beserta pembaruan panduan instalasi siap produksi pada `docs/PANDUAN_INSTALASI.md`.

## Versi 1.0.0 (2 Desember 2026)

- Rilis perdana platform Point of Sale luring-pertama NEXORA berbasis `.NET 8 LTS`, `Avalonia UI 11.3`, dan `SQLCipher AES-256`.
- Penyelesaian seluruh 9 fase arsitektur dan modul inti: Fondasi & Migrasi, Kasir POS, Shift & Kas, Inventori & PO, Keuangan & Ekspor Laporan (CSV/Excel/PDF), CRM & Loyalitas, Restoran & KDS Sinkronisasi LAN, Radar Anomali Kasir, Pusat Perangkat Keras, Keamanan & Backup Terenkripsi `.nxbackup`, serta Aksesibilitas WCAG 2.2 AA.
- Penyediaan dokumentasi lengkap berbahasa Indonesia, atribusi aset CC0 pada `ASSETS_LICENSES.md`, daftar kompatibilitas lisensi `THIRD_PARTY_LICENSES.md`, serta cakupan pengujian unit, integrasi, dan headless UI.
