# Run from the repository root in PowerShell 7. No account or desktop required.
param([string]$Tag)
$ErrorActionPreference = 'Stop'

python -B tools/build_preview.py --release
if ($LASTEXITCODE) { throw 'Release compilation failed' }
python -B tools/build_preview.py --shell-test
if ($LASTEXITCODE) { throw 'Test compilation failed' }

$version = (Get-Item -LiteralPath release/Amused.exe).VersionInfo.ProductVersion
if ($Tag -and $Tag -cne "v$version") { throw 'Version and tag differ' }
$hash = (Get-FileHash -LiteralPath release/Amused.exe -Algorithm SHA256).Hash
if ((Get-Content -LiteralPath release/Amused.exe.sha256) -ne "$hash  Amused.exe") {
    throw 'Checksum mismatch'
}
$test = Start-Process -FilePath .\build\ShellCheck.exe -ArgumentList '--ci' -WindowStyle Hidden -Wait -PassThru
Get-Content -LiteralPath build/ShellCheck/result.txt
if ($test.ExitCode) { throw 'Offline checks failed' }
Write-Output "Amused $version  SHA-256 $hash"
