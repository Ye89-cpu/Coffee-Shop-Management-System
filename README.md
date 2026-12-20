# YncCafe • Final source package

Windows x64, .NET 10, SQL Server, ASP.NET Core MVC. Extract the whole folder into a short path such as D:\YncFinal. Open YncCafe.slnx. Keep the earlier project and a database backup until you finish testing.

## Existing database at AddMenuChoices

1. Stop the old app, including its background reservation worker. Run database/Verify.sql in SSMS on the existing database. Expect ten business migrations ending in 20261221030000_AddMenuChoices, inventory UnitCost precision 23 and scale 6, and zero invalid reservation sources. Do not run BusinessSchema.sql or New-TeamDatabase.ps1 here.
2. From the folder containing YncCafe.slnx run the following in Windows PowerShell 5.1. It builds Release, runs 20 console checks, optionally runs Node checks, and publishes to artifacts/publish. It does not start the site or update SQL. Restore requires NuGet access.

    .\scripts\Check-Release.ps1

3. Check your Wi-Fi IPv4 address with ipconfig. Replace the example IP. Existing Development user secrets are reused on the same Windows account.

    .\scripts\Run-Lan.ps1 -LanIP 192.168.100.5

If DefaultConnection is missing use the following with your actual server name and Windows authentication.

    .\scripts\Run-Lan.ps1 -LanIP 192.168.100.5 -Server 'localhost\SQLEXPRESS' -Database 'CoffeeShopDb'

4. Open https://localhost:7243 on the PC. Regenerate table QR codes if the IP changed. Scan on the same trusted private Wi-Fi. Never expose the Development server publicly. The default launch profile uses localhost.
5. Follow Phase318/README.md for test orders on an isolated database. Starting the app enables the normal reservation expiry worker. No historical test prices have been changed.

If scripts cannot run under local policy, see TEAM_SETUP_GUIDE.md for direct commands.

## Changes and verification

- QR HTTP exceptions in Development now include catalog CSS, JS and numeric photo display URLs. Draft photo access requires admin HTTPS. An empty cart no longer posts duplicate stock checks at startup. Checkout still validates on the server.
- Append &timing=1 after the existing QR token for diagnostics. Keep the URL private. First byte includes network and server time. Menu data measures table lookup and menu queries. Page load includes initial resources. Times overlap. Compare first and second loads. Check that photos, filters and stock checks work on a phone.
- SkiaSharp 3.119.4 replaces ImageSharp. Existing JPEG rows stay intact. New JPEG and PNG files are decoded, oriented, resized to at most 1200 pixels, flattened on white and encoded as JPEG. Try a rotated phone photo, a transparent PNG and replace/remove. Use dotnet publish so native runtime assets are included.
- Keep Phase318 for Release checks. The 16 existing price tests are supplemented with four image checks. Phase318 is optional for the running website.
- The upload supplied the web app, assets and migrations. Phase318 was restored from the earlier test package. Database records, menu photo rows and accounts remain on SQL Server. No backup, private keys, Git history or compiled binaries are included.
- Node simulations check cart initialization, prices and filters. The preparation environment lacked .NET, PowerShell and SQL Server. Verify the Release build, DB scripts and real phone performance locally before deployment.
