# Builds Klikkergonomi.exe and packs it as an MSIX for Microsoft Store.
# Needs MakeAppx.exe from the Windows SDK (installed on GitHub's Windows runners).
# The Store signs the package on upload, so no certificate is needed here.
param(
  [string]$IdentityName = 'Klikkergonomi',
  [string]$Publisher = 'CN=Klikkergonomi',
  [string]$PublisherDisplayName = 'Klikkergonomi',
  [string]$Version = '0.1.0.0'
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

& "$PSScriptRoot\build.ps1"
$stage = Join-Path $PSScriptRoot 'dist\msix'
Remove-Item -Recurse -Force $stage -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force "$stage\Assets" | Out-Null
Copy-Item "$PSScriptRoot\dist\Klikkergonomi.exe" $stage

# Draw the logo in the sizes the Store needs. It is the same mark as public/favicon.svg, on a 64 x 64 grid:
# a blue rounded square, two click rings and a white mouse pointer.
function New-Logo([int]$size, [string]$path) {
  $bmp = New-Object System.Drawing.Bitmap $size, $size
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.SmoothingMode = 'AntiAlias'
  $g.Clear([System.Drawing.Color]::Transparent)
  [float]$u = $size / 64.0
  [float]$d = 30 * $u
  [float]$far = $size - $d
  $box = New-Object System.Drawing.Drawing2D.GraphicsPath
  $box.AddArc([float]0, [float]0, $d, $d, [float]180, [float]90)
  $box.AddArc($far, [float]0, $d, $d, [float]270, [float]90)
  $box.AddArc($far, $far, $d, $d, [float]0, [float]90)
  $box.AddArc([float]0, $far, $d, $d, [float]90, [float]90)
  $box.CloseFigure()
  $blue = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(0x33, 0x68, 0xA0))
  $g.FillPath($blue, $box)
  $g.SetClip($box)
  $mint = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(230, 0xC8, 0xDF, 0xDB)), ([float](3.5 * $u))
  $g.DrawEllipse($mint, [float](11 * $u), [float](8 * $u), [float](22 * $u), [float](22 * $u))
  $sky = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(204, 0x66, 0xA3, 0xBF)), ([float](2.5 * $u))
  $g.DrawEllipse($sky, [float](5 * $u), [float](2 * $u), [float](34 * $u), [float](34 * $u))
  $g.ResetClip()
  $xy = @(22, 19, 22, 47, 29.5, 39.5, 34.3, 50, 38.8, 48, 34, 37.7, 46.5, 37.7)
  $pointer = New-Object 'System.Drawing.PointF[]' 7
  for ($i = 0; $i -lt 7; $i++) {
    $pointer[$i] = New-Object System.Drawing.PointF ([float]($xy[2 * $i] * $u)), ([float]($xy[2 * $i + 1] * $u))
  }
  $white = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
  $g.FillPolygon($white, $pointer)
  $edge = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(0x22, 0x30, 0x3F)), ([float](1.5 * $u))
  $edge.LineJoin = 'Round'
  $g.DrawPolygon($edge, $pointer)
  $g.Dispose(); $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}
New-Logo 50 "$stage\Assets\StoreLogo.png"
New-Logo 44 "$stage\Assets\Square44x44Logo.png"
New-Logo 150 "$stage\Assets\Square150x150Logo.png"

$manifest = Get-Content "$PSScriptRoot\package\AppxManifest.xml" -Raw -Encoding UTF8
$manifest = $manifest.Replace('{IDENTITY_NAME}', $IdentityName).Replace('{PUBLISHER}', $Publisher).Replace('{PUBLISHER_DISPLAY_NAME}', $PublisherDisplayName).Replace('{VERSION}', $Version)
[IO.File]::WriteAllText("$stage\AppxManifest.xml", $manifest, (New-Object Text.UTF8Encoding $false))

$makeappx = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin" -Recurse -Filter makeappx.exe |
  Where-Object FullName -match '\\x64\\' | Sort-Object FullName -Descending | Select-Object -First 1
if (-not $makeappx) { throw 'MakeAppx.exe ble ikke funnet. Installer Windows SDK, eller bygg via GitHub Actions.' }
$out = Join-Path $PSScriptRoot "dist\Klikkergonomi-$Version.msix"
& $makeappx.FullName pack /o /d $stage /p $out
if ($LASTEXITCODE -ne 0) { throw 'Pakking feilet' }
Write-Output "Pakket: $out"
