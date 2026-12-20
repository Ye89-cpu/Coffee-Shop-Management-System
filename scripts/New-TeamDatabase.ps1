# Windows PowerShell 5.1, SQL Server with Windows Authentication, dbo schema.
param([Parameter(Mandatory=$true)][string]$Server,
      [Parameter(Mandatory=$true)][ValidatePattern('^[A-Za-z][A-Za-z0-9_]{0,90}$')][string]$Database)
$ErrorActionPreference='Stop'
$previous=$env:ConnectionStrings__DefaultConnection
Push-Location (Split-Path $PSScriptRoot -Parent)
function Invoke-CafeMigration([string]$Context) {
    dotnet ef database update --project .\YncCafe\YncCafe.csproj --startup-project .\YncCafe\YncCafe.csproj --context $Context --no-build
    if ($LASTEXITCODE -ne 0) { throw "Migration failed for $Context. No automatic database deletion." }
}
try {
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'Tool restore failed.' }
    dotnet build .\YncCafe\YncCafe.csproj
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    $cs=New-Object System.Data.SqlClient.SqlConnectionStringBuilder
    $cs['Data Source']=$Server
    $cs['Integrated Security']=$true
    $cs['TrustServerCertificate']=$true
    $cs['Initial Catalog']='master'
    $db=[System.Data.SqlClient.SqlConnection]::new($cs.ConnectionString)
    try {
        $db.Open()
        $cmd=$db.CreateCommand()
        # CREATE alone fails closed if the name is taken. Never reuse a database.
        $cmd.CommandText="CREATE DATABASE [$Database]"
        [void]$cmd.ExecuteNonQuery()
    } finally { $db.Dispose() }
    $cs['Initial Catalog']=$Database
    $env:ConnectionStrings__DefaultConnection=$cs.ConnectionString
    Invoke-CafeMigration 'CoffeeShopDbContext'
    $db=[System.Data.SqlClient.SqlConnection]::new($cs.ConnectionString)
    try {
        $db.Open()
        $tx=$db.BeginTransaction()
        try {
            $cmd=$db.CreateCommand()
            $cmd.Transaction=$tx
            $cmd.CommandText="IF SCHEMA_NAME() <> 'dbo' OR OBJECT_ID('dbo.Menu') IS NOT NULL OR OBJECT_ID('dbo.Users') IS NULL THROW 51012, 'Unexpected starting schema', 1;"
            [void]$cmd.ExecuteNonQuery()
            $sql=Get-Content .\database\BusinessSchema.sql -Raw -Encoding UTF8
            foreach ($batch in ($sql -split '(?im)^[ \t]*GO[ \t]*\r?$')) {
                if ($batch.Trim()) { $cmd.CommandText=$batch; [void]$cmd.ExecuteNonQuery() }
            }
            $tx.Commit()
        } catch { if ($tx.Connection) { $tx.Rollback() }; throw }
    } finally { $db.Dispose() }
    Invoke-CafeMigration 'CoffeeShopBusinessDbContext'
    Write-Host "New team database ready: $Database. Run database/Verify.sql in SSMS."
} finally {
    $env:ConnectionStrings__DefaultConnection=$previous
    Pop-Location
}
