<#
.SYNOPSIS
    Membangun paket distribusi siap produksi NEXORA untuk seluruh platform target dari lokal.
.DESCRIPTION
    Menjalankan dotnet publish mandiri (self-contained) untuk win-x64, win-arm64,
    linux-x64, linux-arm64, osx-arm64, dan osx-x64. Jika Inno Setup terpasang,
    otomatis mengompilasi pemasang Setup .exe Windows ke folder dist\.
#>
[CmdletBinding()]
param(
    [string]$Version = "1.1.0",
    [string[]]$Targets = @("win-x64", "win-arm64", "linux-x64", "linux-arm64", "osx-arm64", "osx-x64"),
    [switch]$SkipInstallerExe
)

$ErrorActionPreference = 'Stop'
$AkarRepo = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$ProjectDesktop = Join-Path $AkarRepo "src\Nexora.Desktop\Nexora.Desktop.csproj"
$PublishRoot = Join-Path $AkarRepo "publish"
$DistRoot = Join-Path $AkarRepo "dist"

New-Item -ItemType Directory -Path $PublishRoot -Force | Out-Null
New-Item -ItemType Directory -Path $DistRoot -Force | Out-Null

function Find-InnoSetupCompiler {
    $candidates = @(
        (Get-Command "ISCC.exe" -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -ErrorAction SilentlyContinue),
        "C:\Users\$env:USERNAME\SelaBuildTools\InnoSetup6\ISCC.exe",
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
        "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
        "C:\Program Files\Inno Setup 6\ISCC.exe"
    ) | Where-Object { $_ -and (Test-Path $_) }
    return ($candidates | Select-Object -First 1)
}

foreach ($rid in $Targets) {
    $outPublish = Join-Path $PublishRoot $rid
    if (Test-Path $outPublish) {
        Remove-Item $outPublish -Recurse -Force
    }

    Write-Host ">>> Mempublikasikan target $rid (v$Version)..." -ForegroundColor Cyan
    dotnet publish $ProjectDesktop `
        -c Release `
        -r $rid `
        --self-contained true `
        -p:PublishSingleFile=false `
        -p:PublishTrimmed=false `
        -p:Version=$Version `
        -o $outPublish

    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish gagal untuk target $rid"
    }

    if ($rid -like "win-*") {
        Copy-Item (Join-Path $AkarRepo "LICENSE"), `
                  (Join-Path $AkarRepo "THIRD_PARTY_LICENSES.md"), `
                  (Join-Path $AkarRepo "ASSETS_LICENSES.md"), `
                  (Join-Path $AkarRepo "README.md"), `
                  (Join-Path $AkarRepo "installer\windows\Install-Nexora.ps1") `
            -Destination $outPublish -Force

        $zipPath = Join-Path $DistRoot "Nexora-Portable-v$Version-$rid.zip"
        if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
        Compress-Archive -Path (Join-Path $outPublish "*") -DestinationPath $zipPath -CompressionLevel Optimal
    }
    elseif ($rid -like "linux-*") {
        $stageLinux = Join-Path $PublishRoot "stage-$rid"
        if (Test-Path $stageLinux) { Remove-Item $stageLinux -Recurse -Force }
        New-Item -ItemType Directory -Path (Join-Path $stageLinux "app") -Force | Out-Null

        Copy-Item (Join-Path $outPublish "*") (Join-Path $stageLinux "app") -Recurse -Force
        Copy-Item (Join-Path $AkarRepo "installer\linux\install-nexora.sh"), `
                  (Join-Path $AkarRepo "installer\linux\uninstall-nexora.sh"), `
                  (Join-Path $AkarRepo "installer\linux\nexora.desktop"), `
                  (Join-Path $AkarRepo "src\Nexora.Desktop\Assets\nexora-256.png"), `
                  (Join-Path $AkarRepo "LICENSE"), `
                  (Join-Path $AkarRepo "THIRD_PARTY_LICENSES.md"), `
                  (Join-Path $AkarRepo "ASSETS_LICENSES.md") `
            -Destination $stageLinux -Force

        $tarPath = Join-Path $DistRoot "Nexora-Installer-v$Version-$rid.tar.gz"
        if (Test-Path $tarPath) { Remove-Item $tarPath -Force }
        tar -czf $tarPath -C $stageLinux .
        Remove-Item $stageLinux -Recurse -Force
    }
    elseif ($rid -like "osx-*") {
        $stageMac = Join-Path $PublishRoot "stage-$rid"
        if (Test-Path $stageMac) { Remove-Item $stageMac -Recurse -Force }
        $appBundle = Join-Path $stageMac "NEXORA.app"
        New-Item -ItemType Directory -Path (Join-Path $appBundle "Contents\MacOS"), (Join-Path $appBundle "Contents\Resources") -Force | Out-Null

        Copy-Item (Join-Path $outPublish "*") (Join-Path $appBundle "Contents\MacOS") -Recurse -Force
        (Get-Content (Join-Path $AkarRepo "installer\macos\Info.plist") -Raw).Replace("__VERSI__", $Version) |
            Set-Content (Join-Path $appBundle "Contents\Info.plist") -Encoding UTF8 -NoNewline
        Copy-Item (Join-Path $AkarRepo "assets\branding\nexora.icns") (Join-Path $appBundle "Contents\Resources\nexora.icns") -Force
        Copy-Item (Join-Path $AkarRepo "LICENSE") (Join-Path $appBundle "Contents\Resources\LICENSE.txt") -Force
        Copy-Item (Join-Path $AkarRepo "THIRD_PARTY_LICENSES.md"), (Join-Path $AkarRepo "ASSETS_LICENSES.md") (Join-Path $appBundle "Contents\Resources") -Force
        Copy-Item (Join-Path $AkarRepo "installer\macos\install-macos.sh") $stageMac -Force

        $tarMacPath = Join-Path $DistRoot "Nexora-macOS-Bundle-v$Version-$rid.tar.gz"
        if (Test-Path $tarMacPath) { Remove-Item $tarMacPath -Force }
        tar -czf $tarMacPath -C $stageMac .
        Remove-Item $stageMac -Recurse -Force
    }
}

if (-not $SkipInstallerExe) {
    $iscc = Find-InnoSetupCompiler
    if ($iscc) {
        foreach ($rid in ($Targets | Where-Object { $_ -like "win-*" })) {
            $pubDir = Join-Path $PublishRoot $rid
            Write-Host ">>> Mengompilasi Setup Installer Windows ($rid) via Inno Setup..." -ForegroundColor Green
            & $iscc "/DAppVersion=$Version" "/DRid=$rid" "/DPublishDir=$pubDir" (Join-Path $AkarRepo "installer\windows\nexora-setup.iss")
            if ($LASTEXITCODE -ne 0) {
                throw "ISCC.exe gagal mengompilasi installer untuk $rid"
            }
        }
    }
    else {
        Write-Warning "ISCC.exe (Inno Setup 6) tidak ditemukan. Lewati pembuatan Setup .exe."
    }
}

# Tulis ringkasan checksum SHA256
$filesDist = Get-ChildItem $DistRoot -File | Where-Object { $_.Name -ne "SHA256SUMS.txt" }
$checksums = foreach ($f in $filesDist) {
    $h = (Get-FileHash $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    "$h  $($f.Name)"
}
$checksums | Set-Content (Join-Path $DistRoot "SHA256SUMS.txt") -Encoding UTF8

Write-Host ""
Write-Host "Semua paket selesai dibangun pada: $DistRoot" -ForegroundColor Green
Get-ChildItem $DistRoot | Select-Object Name, Length
