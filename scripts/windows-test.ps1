# Solo en una VM desechable de CI, sin instalación anterior.
$ErrorActionPreference = 'Stop'
$root = Join-Path $env:LOCALAPPDATA 'TranslogSupportToolkit'
$probe = Join-Path $env:LOCALAPPDATA 'TranslogSupportToolkit.User/probe'
if ($env:GITHUB_ACTIONS -ne 'true' -or (Test-Path $root) -or (Test-Path $probe)) { throw 'Se requiere un runner limpio.' }
New-Item -ItemType Directory -Path $probe -Force | Out-Null
$key = [Security.Cryptography.RSA]::Create(3072)
$env:UpdatePublicKey = Join-Path $probe 'test.pem'
[IO.File]::WriteAllText($env:UpdatePublicKey, $key.ExportSubjectPublicKeyInfoPem())
$env:DistributionTest = 'true'
foreach ($version in '0.0.1','0.0.2') {
    node scripts/pack.mjs $version
    if ($LASTEXITCODE) { throw "No se pudo preparar $version" }
}
Copy-Item desktop/bin/releases/0.0.2/*.nupkg $probe
Copy-Item desktop/bin/releases/0.0.2/releases.win.json $probe
$feed = Join-Path $probe 'releases.win.json'
$signature = $key.SignData([IO.File]::ReadAllBytes($feed), [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pss)
$key.Dispose()
[IO.File]::WriteAllBytes("$feed.sig", $signature)
$setup = Start-Process desktop/bin/releases/0.0.1/TranslogSupportToolkit-Setup.exe -ArgumentList '--silent' -Wait -PassThru
if ($setup.ExitCode) { throw 'Falló la instalación inicial' }
$exe = Join-Path $root 'current/TranslogSupportToolkit.exe'
Start-Process $exe
for ($i = 0; $i -lt 150; $i++) {
    if (Test-Path "$probe/failed") { throw (Get-Content "$probe/failed") }
    if (Test-Path "$probe/updated") { break }
    Start-Sleep -Seconds 1
}
if ((Get-Content "$probe/updated") -ne '0.0.2') { throw 'No se verificó el reinicio actualizado' }
Get-Process -Name TranslogSupportToolkit -ErrorAction SilentlyContinue | Wait-Process -Timeout 30
$remove = Start-Process "$root/Update.exe" -ArgumentList 'uninstall','--silent' -Wait -PassThru
if ($remove.ExitCode -or (Test-Path $exe)) { throw 'Desinstalación incompleta' }
