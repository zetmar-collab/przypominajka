<#
.SYNOPSIS
  Sklada surowe zrzuty okien na kanwy 1920x1080 wymagane przez Microsoft Store.

.DESCRIPTION
  Wejscie:  build\shots\*.png (z tools\make_screenshots.ps1)
  Wyjscie:  packaging\store-screenshots\*.png (1920x1080, PNG)

  Store wymaga zrzutow o rozmiarze co najmniej 1366x768, a okna aplikacji sa mniejsze,
  wiec kazde ladujemy wysrodkowane na gradientowym tle z krotkim podpisem.
#>
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $root "build\shots"
$out = Join-Path $root "packaging\store-screenshots"
New-Item -ItemType Directory -Path $out -Force | Out-Null

$W = 1920; $H = 1080
$MaxSkala = 1.6

$ujecia = @(
    @{ Plik = "kalendarz.png";     Wynik = "01-kalendarz.png";     Podpis = "Własny kalendarz — imieniny na każdy dzień roku" },
    @{ Plik = "powiadomienie.png"; Wynik = "02-powiadomienie.png"; Podpis = "Przypomnienie o tym, co wypada dzisiaj" },
    @{ Plik = "ustawienia.png";    Wynik = "03-ustawienia.png";    Podpis = "Ty decydujesz jak często i w jakich godzinach" }
)

foreach ($u in $ujecia) {
    $wejscie = Join-Path $src $u.Plik
    if (-not (Test-Path $wejscie)) { Write-Warning "brak $($u.Plik) - pomijam"; continue }

    $zrodlo = [System.Drawing.Image]::FromFile($wejscie)
    $plotno = New-Object System.Drawing.Bitmap $W, $H
    $g = [System.Drawing.Graphics]::FromImage($plotno)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit

    # tlo: gradient w kolorach marki
    $prostokat = New-Object System.Drawing.Rectangle 0, 0, $W, $H
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        $prostokat,
        [System.Drawing.Color]::FromArgb(30, 64, 175),
        [System.Drawing.Color]::FromArgb(59, 130, 246),
        [System.Drawing.Drawing2D.LinearGradientMode]::ForwardDiagonal)
    $g.FillRectangle($grad, $prostokat)

    # podpis
    $font = New-Object System.Drawing.Font("Segoe UI Semibold", 30, [System.Drawing.FontStyle]::Regular)
    $bialy = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
    $format = New-Object System.Drawing.StringFormat
    $format.Alignment = [System.Drawing.StringAlignment]::Center
    $g.DrawString($u.Podpis, $font, $bialy, ($W / 2), 72, $format)

    # okno aplikacji - wysrodkowane, ze skala ograniczona zeby nie rozmazac
    $obszarW = 1560; $obszarH = 780
    $skala = [Math]::Min([Math]::Min($obszarW / $zrodlo.Width, $obszarH / $zrodlo.Height), $MaxSkala)
    $nw = [int]($zrodlo.Width * $skala); $nh = [int]($zrodlo.Height * $skala)
    $x = [int](($W - $nw) / 2); $y = [int](180 + (($obszarH - $nh) / 2))

    # miekki cien pod oknem - cienkie, mocno przezroczyste warstwy, przesuniete w dol
    for ($i = 26; $i -ge 1; $i--) {
        $pedzel = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(4, 10, 20, 60))
        $g.FillRectangle($pedzel, $x - $i, $y - [int]($i * 0.4) + 14, $nw + 2 * $i, $nh + [int]($i * 1.4))
        $pedzel.Dispose()
    }

    $g.DrawImage($zrodlo, $x, $y, $nw, $nh)

    $plotno.Save((Join-Path $out $u.Wynik), [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Host ("  {0}  <- {1} ({2}x{3}, skala {4:N2})" -f $u.Wynik, $u.Plik, $zrodlo.Width, $zrodlo.Height, $skala)

    $g.Dispose(); $plotno.Dispose(); $zrodlo.Dispose(); $grad.Dispose(); $font.Dispose(); $bialy.Dispose()
}

Write-Host ""
Write-Host "Zrzuty do Store: $out"
