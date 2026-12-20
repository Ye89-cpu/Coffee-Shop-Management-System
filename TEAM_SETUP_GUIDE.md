# Windows team setup

Use Windows PowerShell 5.1 from the solution directory with a .NET 10-compatible SDK, Windows x64, SQL Server using Windows authentication, and NuGet access. Node is optional. To trust your local development certificate on your own PC run dotnet dev-certs https --trust.

## New database only

Choose a unique database name on a development instance. Use a login with database creation rights and dbo as default schema. The setup command creates a fresh database and stops if the name is taken. It runs the authentication migration, applies the baseline SQL in a transaction, then runs all business migrations. BusinessBaseline itself is empty. The supplied baseline SQL includes the cost constraint required by PreserveInventoryUnitCost. No script drops a database. If setup fails, retain the incomplete database for diagnosis.

    .\scripts\New-TeamDatabase.ps1 -Server 'localhost\SQLEXPRESS' -Database YncCafe_Team01

Check database/Verify.sql in SSMS. Launch with your actual LAN IP. SeedAdmin prompts for a name, email and password and creates the initial admin if none exists. Omit the switch on later launches.

    .\scripts\Run-Lan.ps1 -Server 'localhost\SQLEXPRESS' -Database YncCafe_Team01 -LanIP 192.168.100.5 -SeedAdmin

Open https://localhost:7243 for staff. Create inventory categories, units, receipts, menus, recipes, options and cafe tables. Publish before testing. The example latte IDs in Phase318 refer to the original test database.

## Direct commands for an existing database

    dotnet build .\YncCafe\YncCafe.csproj -c Release
    dotnet run --project .\Phase318\Phase318.csproj -c Release
    dotnet publish .\YncCafe\YncCafe.csproj -c Release -o .\artifacts\publish

Stop on any failure. For a trusted test LAN replace the server and IP below. If Development secrets supply the correct connection, skip the first line.

    $env:ConnectionStrings__DefaultConnection='Server=localhost\SQLEXPRESS;Database=CoffeeShopDb;Integrated Security=True;TrustServerCertificate=True'
    $env:ASPNETCORE_ENVIRONMENT='Development'
    $env:ASPNETCORE_HTTPS_PORT='7243'
    $env:QrOrdering__BaseUrl='http://192.168.100.5:5080'
    $env:QrOrdering__AllowLocalHttp='true'
    dotnet run --project .\YncCafe\YncCafe.csproj --no-launch-profile --urls "http://192.168.100.5:5080;https://localhost:7243"

## Handoff

Keep credentials, SQL backups and QR tokens out of Git. Run checks after merging team changes. For deployment configure ConnectionStrings__DefaultConnection securely, use a reachable HTTPS QrOrdering__BaseUrl, disable local HTTP, and review dependency licenses and native assets.
