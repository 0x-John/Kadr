param(
    [string]$Iscc,
    [string]$Destination = (Join-Path $PSScriptRoot 'dist-installer')
)
$ErrorActionPreference = 'Stop'
if (-not $Iscc) {
    $isccCommand = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($isccCommand) { $Iscc = $isccCommand.Source }
    elseif (Test-Path -LiteralPath 'C:\Program Files (x86)\Inno Setup 7\ISCC.exe') { $Iscc = 'C:\Program Files (x86)\Inno Setup 7\ISCC.exe' }
    else { throw 'Supply -Iscc with the path to an Inno Setup 7.1+ ISCC.exe compiler.' }
}
$payloadDirectory = Join-Path $PSScriptRoot 'dist'
& (Join-Path $PSScriptRoot 'build.ps1') -Destination $payloadDirectory
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LICENSE.txt'),(Join-Path $PSScriptRoot 'Kadr.txt') -Destination $payloadDirectory -Force
New-Item -ItemType Directory -Path $Destination -Force | Out-Null
& $Iscc ('/DPayloadDir=' + $payloadDirectory) ('/DSetupOutput=' + [System.IO.Path]::GetFullPath($Destination)) (Join-Path $PSScriptRoot 'installer\LocalShot.iss')
if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed.' }
