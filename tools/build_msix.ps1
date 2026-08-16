<#
.SYNOPSIS
  Buduje pakiet MSIX aplikacji "Imieniny i Rocznice" do wysylki w Microsoft Store.

.DESCRIPTION
  1. publikuje aplikacje (self-contained, win-x64, katalog - nie single-file),
  2. kopiuje grafiki i manifest,
  3. pakuje wszystko przez makeappx.exe z Windows SDK.

  Wynikowy plik: dist\ImieninyiRocznice_<wersja>_x64.msix

  Pakiet jest NIEPODPISANY - tak trafia do Partner Center, Microsoft podpisuje go sam.
  Do lokalnego testu instalacji uzyj przelacznika -Podpisz (tworzy certyfikat testowy).

.PARAMETER Wersja
  Wersja pakietu w formacie a.b.c.d. Store wymaga, aby ostatni czlon byl 0.

.PARAMETER Podpisz
  Podpisuje pakiet certyfikatem testowym (tylko do instalacji na wlasnym komputerze).
#>
param(
    [string]$Wersja = "1.0.0.0",
    [switch]$Podpisz
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$staging = Join-Path $root "build\msix"
$dist = Join-Path $root "dist"
$msix = Join-Path $dist "ImieninyiRocznice_${Wersja}_x64.msix"

if ($Wersja -notmatch '^\d+\.\d+\.\d+\.0$') {
    throw "Wersja musi miec format a.b.c.0 (Store wymaga zera na ostatniej pozycji). Podano: $Wersja"
}

# --- makeappx z Windows SDK ---
$sdkBin = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin" -Directory |
    Where-Object { $_.Name -match '^10\.' } |
    Sort-Object Name -Descending |
    ForEach-Object { Join-Path $_.FullName "x64" } |
    Where-Object { Test-Path (Join-Path $_ "makeappx.exe") } |
    Select-Object -First 1
if (-not $sdkBin) { throw "Nie znaleziono makeappx.exe - zainstaluj Windows 10/11 SDK." }
$makeappx = Join-Path $sdkBin "makeappx.exe"
$signtool = Join-Path $sdkBin "signtool.exe"
Write-Host "Windows SDK: $sdkBin"

# --- 1. publikacja ---
Write-Host "Publikowanie aplikacji..."
if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
New-Item -ItemType Directory -Path $staging -Force | Out-Null

dotnet publish (Join-Path $root "src\Przypominajka\Przypominajka.csproj") `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=false -p:DebugType=none `
    -o $staging --nologo -v q
if ($LASTEXITCODE -ne 0) { throw "dotnet publish zwrocil blad $LASTEXITCODE" }

# pliki zbedne w pakiecie
Get-ChildItem $staging -Include *.pdb, *.xml -Recurse | Remove-Item -Force -ErrorAction SilentlyContinue

# --- 2. grafiki i manifest ---
Write-Host "Kopiowanie zasobow pakietu..."
Copy-Item (Join-Path $root "packaging\Assets") $staging -Recurse -Force
$manifest = Join-Path $staging "AppxManifest.xml"
Copy-Item (Join-Path $root "packaging\AppxManifest.xml") $manifest -Force

# wersja wstrzykiwana do manifestu
[xml]$xml = Get-Content $manifest
$xml.Package.Identity.Version = $Wersja
$xml.Save($manifest)
Write-Host "Wersja pakietu: $Wersja"

# --- 3. pakowanie ---
New-Item -ItemType Directory -Path $dist -Force | Out-Null
if (Test-Path $msix) { Remove-Item $msix -Force }

Write-Host "Pakowanie MSIX..."
& $makeappx pack /d $staging /p $msix /o
if ($LASTEXITCODE -ne 0) { throw "makeappx zwrocil blad $LASTEXITCODE" }

$mb = [math]::Round((Get-Item $msix).Length / 1MB, 1)
Write-Host ""
Write-Host "GOTOWE (do Microsoft Store, niepodpisany): $msix  ($mb MB)"

# --- 4. opcjonalny podpis testowy ---
# Podpisany testowo pakiet to OSOBNY plik - pakiet dla Store musi zostac niepodpisany,
# inaczej Partner Center go odrzuci.
if ($Podpisz) {
    $subject = $xml.Package.Identity.Publisher
    $msixTest = [IO.Path]::ChangeExtension($msix, $null).TrimEnd('.') + "_TEST.msix"
    $cer = Join-Path $dist "ImieninyiRocznice_TEST.cer"

    Write-Host ""
    Write-Host "Przygotowanie kopii testowej..."
    Copy-Item $msix $msixTest -Force

    $cert = Get-ChildItem Cert:\CurrentUser\My | Where-Object { $_.Subject -eq $subject } | Select-Object -First 1
    if (-not $cert) {
        Write-Host "Tworzenie certyfikatu testowego ($subject)..."
        $cert = New-SelfSignedCertificate -Type Custom -Subject $subject `
            -KeyUsage DigitalSignature -FriendlyName "Imieniny i Rocznice (test)" `
            -CertStoreLocation "Cert:\CurrentUser\My" `
            -NotAfter (Get-Date).AddYears(1) `
            -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.3", "2.5.29.19={text}")
    }
    else {
        Write-Host "Uzywam istniejacego certyfikatu testowego ($($cert.Thumbprint))."
    }

    & $signtool sign /fd SHA256 /sha1 $cert.Thumbprint $msixTest
    if ($LASTEXITCODE -ne 0) { throw "signtool zwrocil blad $LASTEXITCODE" }

    Export-Certificate -Cert $cert -FilePath $cer -Force | Out-Null

    Write-Host ""
    Write-Host "PAKIET TESTOWY: $msixTest"
    Write-Host "CERTYFIKAT:     $cer"
    Write-Host ""
    Write-Host "Zeby go zainstalowac, w PowerShellu URUCHOMIONYM JAKO ADMINISTRATOR:"
    Write-Host "  Import-Certificate -FilePath `"$cer`" -CertStoreLocation Cert:\LocalMachine\TrustedPeople"
    Write-Host "  Add-AppxPackage `"$msixTest`""
    Write-Host ""
    Write-Host "Po tescie warto usunac zaufanie:"
    Write-Host "  Get-ChildItem Cert:\LocalMachine\TrustedPeople | Where-Object Subject -eq '$subject' | Remove-Item"
}
