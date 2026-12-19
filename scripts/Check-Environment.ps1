$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
foreach ($name in @('git','dotnet','sqlcmd')) { if (-not (Get-Command $name -ErrorAction SilentlyContinue)) { throw "Missing prerequisite: $name" } }
dotnet --list-sdks
if ($LASTEXITCODE -ne 0) { throw 'SDK check failed' }
foreach ($file in @('YncCafe/YncCafe.csproj','dotnet-tools.json','database/BusinessSchema.sql')) { if (-not (Test-Path $file)) { throw "Missing $file" } }
Get-Service -Name 'MSSQL*' -ErrorAction SilentlyContinue | Select-Object Name,Status
dotnet tool restore
if ($LASTEXITCODE -ne 0) { throw 'Tool restore failed' }
dotnet tool run dotnet-ef --version
if ($LASTEXITCODE -ne 0) { throw 'EF check failed' }
