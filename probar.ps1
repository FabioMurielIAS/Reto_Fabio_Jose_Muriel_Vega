# Ejecuta todas las pruebas: dominio + API (.NET, con Docker en marcha) y cliente (web).
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
dotnet test
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
if (-not (Test-Path web/node_modules)) { npm --prefix web ci; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE } }
npm --prefix web test
exit $LASTEXITCODE
