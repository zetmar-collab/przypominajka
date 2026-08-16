<#
.SYNOPSIS
  Robi zrzuty okien aplikacji do listingu w Microsoft Store.

.DESCRIPTION
  Uruchamia po kolei poszczegolne okna, przenosi je na wierzch i zapisuje surowe
  zrzuty do build\shots\*.png. Skladanie na kanwe 1920x1080 robi tools\make_store_shots.py.

  Domyslnie korzysta z zainstalowanego pakietu MSIX (zeby listing pokazywal
  dokladnie to, co idzie do Sklepu). Parametrem -Exe mozna wskazac inny plik.
#>
param(
    [string]$Exe = "",
    [string]$OutDir = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
if (-not $OutDir) { $OutDir = Join-Path $root "build\shots" }

if (-not $Exe) {
    $pkg = Get-AppxPackage MarekZettel-zetmar.ImieninyiRocznice -ErrorAction SilentlyContinue
    if (-not $pkg) { throw "Pakiet nie jest zainstalowany. Podaj -Exe <sciezka>." }
    $Exe = Join-Path $pkg.InstallLocation "Przypominajka.exe"
}
if (-not (Test-Path $Exe)) { throw "Nie znaleziono pliku: $Exe" }

New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
Add-Type -AssemblyName System.Drawing

Add-Type @"
using System;
using System.Text;
using System.Runtime.InteropServices;
public class Win {
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
  public delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
  // PrintWindow kopiuje zawartosc okna nawet gdy jest zaslonione - proces w tle
  // nie moze w Windows wysunac okna na wierzch, wiec zrzut z ekranu lapalby cudze okna.
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
}
"@

function Get-AppWindows([int]$ProcId) {
    $wyniki = New-Object System.Collections.ArrayList
    $cb = [Win+EnumProc] {
        param($h, $l)
        $wpid = 0
        [Win]::GetWindowThreadProcessId($h, [ref]$wpid) | Out-Null
        if ($wpid -eq $ProcId -and [Win]::IsWindowVisible($h)) {
            $sb = New-Object Text.StringBuilder 256
            [Win]::GetWindowText($h, $sb, 256) | Out-Null
            $r = New-Object Win+RECT
            [Win]::GetWindowRect($h, [ref]$r) | Out-Null
            $w = $r.R - $r.L; $ht = $r.B - $r.T
            if ($w -gt 120 -and $ht -gt 80) {
                [void]$wyniki.Add([pscustomobject]@{
                    H = $h; Title = $sb.ToString(); X = $r.L; Y = $r.T; W = $w; H2 = $ht
                })
            }
        }
        return $true
    }
    [Win]::EnumWindows($cb, [IntPtr]::Zero) | Out-Null
    return $wyniki
}

function Stop-App {
    Get-Process Przypominajka -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Milliseconds 800
}

function Save-Window($okno, [string]$plik) {
    [Win]::ShowWindow($okno.H, 5) | Out-Null      # SW_SHOW
    [Win]::SetForegroundWindow($okno.H) | Out-Null
    Start-Sleep -Milliseconds 900

    $r = New-Object Win+RECT
    [Win]::GetWindowRect($okno.H, [ref]$r) | Out-Null
    $w = $r.R - $r.L; $h = $r.B - $r.T

    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $hdc = $g.GetHdc()
    $ok = [Win]::PrintWindow($okno.H, $hdc, 2)    # PW_RENDERFULLCONTENT
    $g.ReleaseHdc($hdc)

    if (-not $ok) {
        $g.CopyFromScreen($r.L, $r.T, 0, 0, $bmp.Size)
        Write-Warning "  PrintWindow odmowil, uzyto zrzutu ekranu (okno moglo byc zaslonione)"
    }

    $sciezka = Join-Path $OutDir $plik
    $bmp.Save($sciezka, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    Write-Host ("  zapisano {0}  ({1}x{2})  '{3}'" -f $plik, $w, $h, $okno.Title)
}

function Capture([string]$argumenty, [string]$dopasujTytul, [string]$plik) {
    Stop-App
    if ($argumenty) { $p = Start-Process $Exe -ArgumentList $argumenty -PassThru }
    else { $p = Start-Process $Exe -PassThru }
    Start-Sleep -Seconds 6

    $proc = Get-Process Przypominajka -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $proc) { Write-Warning "  aplikacja nie wystartowala ($argumenty)"; return }

    $okna = Get-AppWindows $proc.Id
    $cel = if ($dopasujTytul) { $okna | Where-Object { $_.Title -like "*$dopasujTytul*" } | Select-Object -First 1 }
           else { $okna | Where-Object { $_.Title -eq "" } | Select-Object -First 1 }

    if (-not $cel) {
        Write-Warning ("  nie znaleziono okna '{0}'. Widoczne: {1}" -f $dopasujTytul, (($okna | ForEach-Object { "'$($_.Title)' $($_.W)x$($_.H2)" }) -join ", "))
        return
    }
    Save-Window $cel $plik
}

# stan dobowy odkladamy na bok - inaczej wyczerpany limit pokazan zablokuje zrzut powiadomienia
$stan = Join-Path $env:APPDATA "Przypominajka\stan.json"
$kopia = "$stan.bak"
if (Test-Path $stan) { Copy-Item $stan $kopia -Force; Remove-Item $stan -Force }

try {
    Write-Host "Zrzut: powiadomienie"
    Capture "" "" "powiadomienie.png"

    Write-Host "Zrzut: kalendarz"
    Capture "--kalendarz" "Kalendarz" "kalendarz.png"

    Write-Host "Zrzut: ustawienia"
    Capture "--ustawienia" "Ustawienia" "ustawienia.png"
}
finally {
    Stop-App
    if (Test-Path $kopia) { Move-Item $kopia $stan -Force }
    Write-Host ""
    Write-Host "Surowe zrzuty: $OutDir"
}
