param([string]$Server='localhost',[string]$Database='YncCafe_Dev')
$ErrorActionPreference='Stop'
Set-Location (Join-Path $PSScriptRoot '..')
if ($Database -notmatch '^YncCafe_[A-Za-z0-9_]{1,100}$') { throw 'Use a new database name beginning YncCafe_' }
if ($Server -match '[;"\r\n]') { throw 'Invalid server name' }
if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) { throw 'Install sqlcmd first' }
$schema = (Resolve-Path 'database/BusinessSchema.sql').Path
$project = 'YncCafe/YncCafe.csproj'
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:ConnectionStrings__DefaultConnection="Server=$Server;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True;"
function Assert-Exit { if ($LASTEXITCODE -ne 0) { throw 'Command failed. Stop; inspect the output before retrying.' } }
sqlcmd -S $Server -d master -E -C -b -Q "IF DB_ID(N'$Database') IS NOT NULL THROW 50000, 'Database already exists; choose a new name.', 1;"
Assert-Exit
dotnet tool restore
Assert-Exit
dotnet tool run dotnet-ef database update --context CoffeeShopDbContext --project $project --connection $env:ConnectionStrings__DefaultConnection
Assert-Exit
$temp = [IO.Path]::GetTempFileName()
try {
  $sql = "SET XACT_ABORT ON;`r`nBEGIN TRANSACTION;`r`nGO`r`n" + (Get-Content $schema -Raw) + "`r`nGO`r`nCOMMIT TRANSACTION;`r`nGO`r`n"
  Set-Content -LiteralPath $temp -Value $sql -Encoding UTF8
  sqlcmd -S $Server -d $Database -E -C -I -b -i $temp
  Assert-Exit
} finally { Remove-Item -LiteralPath $temp -ErrorAction SilentlyContinue }
dotnet tool run dotnet-ef database update --context CoffeeShopBusinessDbContext --project $project --connection $env:ConnectionStrings__DefaultConnection
Assert-Exit
sqlcmd -S $Server -d $Database -E -C -I -b -Q "SELECT DB_NAME() AS DatabaseName; SELECT name FROM sys.tables ORDER BY name; IF (SELECT COUNT(*) FROM sys.tables) <> 22 THROW 50001, 'Unexpected table count', 1; SELECT RoleId, RoleName FROM dbo.Roles; SELECT * FROM dbo.__EFMigrationsHistory; SELECT * FROM dbo.__EFMigrationsHistory_Business;"
Assert-Exit
Write-Host 'Database setup completed.' -ForegroundColor Green
