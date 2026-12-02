; Script Inno Setup untuk NEXORA Enterprise Point of Sale
; Kompilasi via CLI:
;   ISCC.exe /DAppVersion=1.1.0 /DRid=win-x64 /DPublishDir="..\..\publish\win-x64" installer\windows\nexora-setup.iss

#ifndef AppVersion
  #define AppVersion "1.1.0"
#endif

#ifndef Rid
  #define Rid "win-x64"
#endif

#ifndef PublishDir
  #define PublishDir "..\..\publish\" + Rid
#endif

#define AppName "NEXORA Point of Sale"
#define AppShortName "NEXORA"
#define AppPublisher "NEXORA Open Source POS"
#define AppURL "https://github.com/hairift/Point-of-Sale"
#define AppExeName "Nexora.Desktop.exe"

[Setup]
AppId={{7A3D8E91-4B2C-4F6D-9E12-6C5A8B7F3D10}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} v{#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppURL}
AppSupportURL={#AppURL}/issues
AppUpdatesURL={#AppURL}/releases
AppCopyright=Lisensi GNU AGPL-3.0 - Kontributor NEXORA
VersionInfoVersion={#AppVersion}.0
DefaultDirName={autopf}\{#AppShortName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
LicenseFile=..\..\LICENSE
InfoBeforeFile=INFO_INSTALASI_WINDOWS.txt
OutputDir=..\..\dist
OutputBaseFilename=Nexora-Setup-v{#AppVersion}-{#Rid}
SetupIconFile=..\..\src\Nexora.Desktop\Assets\nexora.ico
UninstallDisplayIcon={app}\{#AppExeName}
UninstallDisplayName={#AppName}
WizardStyle=modern
WizardImageFile=wizard-large.bmp
WizardSmallImageFile=wizard-small.bmp
Compression=lzma2/max
SolidCompression=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible arm64
#if Rid == "win-arm64"
ArchitecturesInstallIn64BitMode=arm64
#else
ArchitecturesInstallIn64BitMode=x64compatible
#endif
ChangesAssociations=no
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "indonesian"; MessagesFile: "compiler:Default.isl"

[Messages]
WelcomeLabel1=Selamat Datang di Pemasang [name]
WelcomeLabel2=Panduan ini akan memasang [name/ver] secara luring penuh di komputer Anda.%n%nSeluruh transaksi kasir, basis data SQLCipher terenkripsi, dan perangkat keras toko berjalan lokal tanpa perlu koneksi internet.
ClickNext=Klik Lanjut untuk meneruskan, atau Batal untuk keluar dari pemasang.
ButtonNext=&Lanjut >
ButtonBack=< &Kembali
ButtonCancel=&Batal
ButtonInstall=&Pasang
ButtonFinish=&Selesai
WizardLicense=Perjanjian Lisensi Sumber Terbuka (GNU AGPL-3.0)
LicenseLabel=Mohon baca persyaratan lisensi sumber terbuka sebelum melanjutkan pemasangan.
LicenseLabel3=Anda harus menyetujui persyaratan lisensi GNU AGPL-3.0 ini sebelum melanjutkan pemasangan.
LicenseAccepted=Saya &menyetujui persyaratan lisensi GNU AGPL-3.0
LicenseNotAccepted=Saya &tidak menyetujui lisensi tersebut
InfoBeforeLabel=Informasi Penting & Akun Awal
InfoBeforeClickLabel=Setelah membaca informasi operasional dan PIN awal di bawah ini, klik Lanjut untuk meneruskan.
SelectDirLabel3=Pemasang akan memasang [name] ke folder berikut.
SelectDirBrowseLabel=Klik Lanjut untuk meneruskan, atau Ubah untuk memilih folder lain.
SelectTasksLabel2=Pilih tugas tambahan yang diinginkan saat pemasangan [name]:
ReadyLabel1=Pemasang siap memulai pemasangan [name] ke komputer Anda.
InstallingLabel=Harap tunggu sementara Pemasang menyalin berkas [name] ke komputer Anda.
FinishedHeadingLabel=Pemasangan [name] Selesai
FinishedLabelNoIcons=Pemasang telah selesai memasang [name] di komputer Anda.
FinishedLabel=Pemasang telah selesai memasang [name] di komputer Anda. Aplikasi dapat dijalankan melalui pintasan Desktop atau Menu Mulai.
ClickFinish=Klik Selesai untuk menutup Pemasang.

[CustomMessages]
indonesian.TugasIkonDesktop=Buat pintasan di &Desktop (disarankan untuk kasir)
indonesian.GrupIkonTambahan=Pintasan tambahan:
indonesian.JalankanSekarang=Jalankan {#AppName} sekarang

[Tasks]
Name: "desktopicon"; Description: "{cm:TugasIkonDesktop}"; GroupDescription: "{cm:GrupIkonTambahan}"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\THIRD_PARTY_LICENSES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\ASSETS_LICENSES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\..\README.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"; IconFilename: "{app}\{#AppExeName}"; Comment: "Jalankan aplikasi kasir luring {#AppName}"
Name: "{group}\Dokumentasi & Panduan"; Filename: "{app}\README.md"
Name: "{group}\Copot Pemasangan {#AppShortName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; IconFilename: "{app}\{#AppExeName}"; Tasks: desktopicon; Comment: "Jalankan aplikasi kasir luring {#AppName}"

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:JalankanSekarang}"; Flags: nowait postinstall skipifsilent
