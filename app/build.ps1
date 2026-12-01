# Builds Klikkergonomi.exe with the C# compiler that ships with Windows. No installs needed.
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$out = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force $out | Out-Null
& $csc /nologo /target:winexe /optimize+ /platform:anycpu `
  /out:"$out\Klikkergonomi.exe" `
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll `
  "$PSScriptRoot\Klikkergonomi.cs"
if ($LASTEXITCODE -ne 0) { throw "Bygget feilet" }
Write-Output "Bygget: $out\Klikkergonomi.exe"
