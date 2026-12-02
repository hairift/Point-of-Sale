<#
.SYNOPSIS
    Pemasang cepat NEXORA Point of Sale untuk paket ZIP portabel Windows.
.DESCRIPTION
    Menyalin paket biner terpublikasi ke folder permanen pengguna, membuat pintasan
    Desktop dan Menu Mulai Windows, mendaftarkan entri Uninstall, lalu menawarkan
    untuk langsung menjalankan Nexora.Desktop.exe.
#>
[CmdletBinding()]
param(
    [string]$SourceDir = $PSScriptRoot,
    [string]$InstallDir = "$env:LOCALAPPDATA\Programs\NEXORA",
    [switch]$AcceptLicense,
    [switch]$NoLaunch
)

$ErrorActionPreference = 'Stop'

# Cari lokasi Nexora.Desktop.exe secara otomatis (dari folder skrip atau root ekstrak ZIP)
$KandidatExe = @(
    (Join-Path $SourceDir "Nexora.Desktop.exe"),
    (Join-Path (Split-Path $SourceDir -Parent) "Nexora.Desktop.exe"),
    (Join-Path (Get-Location) "Nexora.Desktop.exe")
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $KandidatExe) {
    throw "Nexora.Desktop.exe tidak ditemukan di sekitar direktori skrip. Jalankan skrip ini dari dalam folder hasil ekstrak rilis Windows."
}

$SumberBiner = Split-Path $KandidatExe -Parent

Write-Host "=====================================================" -ForegroundColor Cyan
Write-Host "  Pemasang Lokal NEXORA Enterprise Point of Sale" -ForegroundColor Cyan
Write-Host "=====================================================" -ForegroundColor Cyan
Write-Host "Sumber biner  : $SumberBiner"
Write-Host "Tujuan pasang : $InstallDir"
Write-Host "Lisensi       : GNU AGPL-3.0 (https://www.gnu.org/licenses/agpl-3.0.html)"
Write-Host ""

if (-not $AcceptLicense) {
    $jawab = Read-Host "Apakah Anda menyetujui lisensi GNU AGPL-3.0 dan melanjutkan pemasangan? (y/N)"
    if ($jawab -notin @('y', 'Y', 'ya', 'YA')) {
        Write-Host "Pemasangan dibatalkan oleh pengguna." -ForegroundColor Yellow
        exit 1
    }
}

New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
Write-Host "Menyalin berkas aplikasi..." -ForegroundColor Green
Copy-Item -Path (Join-Path $SumberBiner "*") -Destination $InstallDir -Recurse -Force

$TargetExe = Join-Path $InstallDir "Nexora.Desktop.exe"
$WshShell = New-Object -ComObject WScript.Shell

# Buat pintasan Desktop
$DesktopLnk = Join-Path ([Environment]::GetFolderPath('Desktop')) "NEXORA Point of Sale.lnk"
$ShortcutDesktop = $WshShell.CreateShortcut($DesktopLnk)
$ShortcutDesktop.TargetPath = $TargetExe
$ShortcutDesktop.WorkingDirectory = $InstallDir
$ShortcutDesktop.IconLocation = "$TargetExe,0"
$ShortcutDesktop.Description = "NEXORA Enterprise Point of Sale (Offline-First)"
$ShortcutDesktop.Save()

# Buat pintasan Start Menu
$StartMenuDir = Join-Path ([Environment]::GetFolderPath('Programs')) "NEXORA Point of Sale"
New-Item -ItemType Directory -Path $StartMenuDir -Force | Out-Null
$StartMenuLnk = Join-Path $StartMenuDir "NEXORA Point of Sale.lnk"
$ShortcutMenu = $WshShell.CreateShortcut($StartMenuLnk)
$ShortcutMenu.TargetPath = $TargetExe
$ShortcutMenu.WorkingDirectory = $InstallDir
$ShortcutMenu.IconLocation = "$TargetExe,0"
$ShortcutMenu.Description = "NEXORA Enterprise Point of Sale (Offline-First)"
$ShortcutMenu.Save()

Write-Host ""
Write-Host "Pemasangan selesai!" -ForegroundColor Green
Write-Host "  Aplikasi : $TargetExe"
Write-Host "  Pintasan : Desktop & Menu Mulai Windows"
Write-Host "  Akun Awal: OWNER01 (PIN 123456) / KASIR01 (PIN 112233)"

if (-not $NoLaunch) {
    Start-Process -FilePath $TargetExe -WorkingDirectory $InstallDir
}
