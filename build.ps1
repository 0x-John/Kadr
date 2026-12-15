param([string]$Destination = (Join-Path $PSScriptRoot 'dist'))
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'Required .NET Framework 4.8 C# compiler was not found.' }
New-Item -ItemType Directory -Path $Destination -Force | Out-Null
$sourceFiles = Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | Select-Object -ExpandProperty FullName
$arguments = @('/nologo','/target:winexe','/platform:x64','/optimize+','/utf8output','/codepage:65001',('/out:' + (Join-Path $Destination 'Kadr.exe')),('/win32manifest:' + (Join-Path $PSScriptRoot 'app.manifest')),'/reference:System.dll','/reference:System.Core.dll','/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll','/reference:System.Runtime.Serialization.dll')
if (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'app.ico')) { $arguments += '/win32icon:' + (Join-Path $PSScriptRoot 'app.ico') }
& $compiler @arguments @sourceFiles
if ($LASTEXITCODE -ne 0) { throw 'Kadr build failed.' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LocalShot.exe.config') -Destination (Join-Path $Destination 'Kadr.exe.config') -Force
Write-Output (Join-Path $Destination 'Kadr.exe')
