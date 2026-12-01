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

# Draw the logo (lime circle with a dark "+") in the sizes the Store needs.
function New-Logo([int]$size, [string]$path) {
  $bmp = New-Object System.Drawing.Bitmap $size, $size
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.SmoothingMode = 'AntiAlias'
  $g.Clear([System.Drawing.Color]::Transparent)
  $m = [Math]::Max(1, [int]($size * 0.04))
  $g.FillEllipse((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(0xd1, 0xff, 0x5a))), $m, $m, $size - 2 * $m, $size - 2 * $m)
  $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(0x13, 0x25, 0x1f)), ([float]($size * 0.12))
  $a = $size * 0.27; $b = $size * 0.73; $c = $size / 2
  $g.DrawLine($pen, [float]$c, [float]$a, [float]$c, [float]$b)
  $g.DrawLine($pen, [float]$a, [float]$c, [float]$b, [float]$c)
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
