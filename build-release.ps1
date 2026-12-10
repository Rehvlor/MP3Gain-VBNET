<#
  build-release.ps1 - builds MP3 Gain & Convert and its installer

    .\build-release.ps1                  # version from MP3Gain\MP3Gain.vbproj
    .\build-release.ps1 -Version 2.2.0

  Output: dist\MP3GainConvert-Setup-<version>.exe

  Code signing (optional; without it the files are not signed):
    a certificate in the Windows certificate store:
      $env:MP3GAIN_SIGN_THUMBPRINT = '<SHA-1 thumbprint>'
    or a .pfx file:
      $env:MP3GAIN_SIGN_PFX = 'C:\path\cert.pfx'; $env:MP3GAIN_SIGN_PFX_PASSWORD = '...'
  MP3GainConvert.exe, MP3GainConvert.dll, the setup and its uninstaller are then signed
  (SHA-256, RFC 3161 time stamp) and the signatures are checked.
#>
param(
    [string]$Version = '',
    [string]$TimestampUrl = 'http://timestamp.digicert.com',
    # only for a test (self-signed) certificate, which Windows does not trust
    [switch]$SkipVerify
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$proj = Join-Path $root 'MP3Gain\MP3Gain.vbproj'
$publish = Join-Path $root 'publish'
$dist = Join-Path $root 'dist'

if ($Version -eq '') {
    $Version = ([xml](Get-Content $proj)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
}
Write-Host "Version $Version"

# ---- tools
$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
          "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
          "$env:ProgramFiles\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 not found (winget install JRSoftware.InnoSetup)' }

$signArgs = $null
if ($env:MP3GAIN_SIGN_THUMBPRINT) {
    $signArgs = @('/sha1', $env:MP3GAIN_SIGN_THUMBPRINT)
} elseif ($env:MP3GAIN_SIGN_PFX) {
    $signArgs = @('/f', $env:MP3GAIN_SIGN_PFX)
    if ($env:MP3GAIN_SIGN_PFX_PASSWORD) { $signArgs += @('/p', $env:MP3GAIN_SIGN_PFX_PASSWORD) }
}
$signtool = $null
if ($signArgs) {
    $signtool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe" -ErrorAction SilentlyContinue |
                Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
    if (-not $signtool) { throw 'signtool.exe not found (Windows SDK)' }
    Write-Host "Signing with $signtool"
} else {
    Write-Warning 'No certificate configured (MP3GAIN_SIGN_THUMBPRINT / MP3GAIN_SIGN_PFX): the files are NOT signed.'
}

function Invoke-Sign([string[]]$files) {
    & $signtool sign /fd sha256 /tr $TimestampUrl /td sha256 @signArgs @files
    if ($LASTEXITCODE -ne 0) { throw "signtool sign failed ($LASTEXITCODE)" }
    if ($SkipVerify) { return }
    & $signtool verify /pa @files
    if ($LASTEXITCODE -ne 0) { throw "signtool verify failed ($LASTEXITCODE)" }
}

# ---- program
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
dotnet publish $proj -c Release -o $publish -nologo -v q "-p:Version=$Version" "-p:AssemblyVersion=$Version.0" "-p:FileVersion=$Version.0"
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }
Remove-Item (Join-Path $publish '*.pdb'), (Join-Path $publish 'LEIA-ME.txt') -ErrorAction SilentlyContinue

if ($signArgs) {
    Invoke-Sign @((Join-Path $publish 'MP3GainConvert.exe'), (Join-Path $publish 'MP3GainConvert.dll'))
}

# ---- installer
New-Item -ItemType Directory -Force $dist | Out-Null
$isccArgs = @("/DAppVersion=$Version", "/DSourceDir=$publish", "/DOutputDir=$dist", '/Qp')
if ($signArgs) {
    # ($q is a quote for Inno Setup: quotes inside the argument would be broken by PowerShell 5.1)
    $cmd = '$q' + $signtool + '$q sign /fd sha256 /tr ' + $TimestampUrl + ' /td sha256 ' +
           (($signArgs | ForEach-Object { '$q' + $_ + '$q' }) -join ' ') + ' $f'
    $isccArgs += @('/DSign', "/Ssigntool=$cmd")
}
& $iscc @isccArgs (Join-Path $root 'installer\MP3GainConvert.iss')
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup failed' }

$setup = Join-Path $dist "MP3GainConvert-Setup-$Version.exe"
if ($signArgs -and -not $SkipVerify) {
    & $signtool verify /pa $setup
    if ($LASTEXITCODE -ne 0) { throw 'the setup is not signed correctly' }
}
Write-Host "Done: $setup"
