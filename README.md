# YncCafe — Team Setup

For everyone who already cloned the old project. Use PowerShell in your existing repository. No need to clone again.

### 1. Update to the new master

Stop the app and close Visual Studio. Run `git status` first. Back up any local changes or unpublished commits before updating. If Git reports a conflict or an error, stop.

```powershell
git fetch origin; if ($LASTEXITCODE -eq 0) { git switch master; if ($LASTEXITCODE -eq 0) { git pull --ff-only origin master } }
```

### 2. Database setup (first time only)

Keep your old database and back it up using SSMS (Tasks > Back Up > Full). The new project needs a new compatible schema.

Make sure .NET 10-compatible SDK, SQL Server and sqlcmd are installed.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Check-Environment.ps1
```

Check your SQL Server name and current IPv4 address:

```powershell
Get-Service -Name 'MSSQL*' | Select-Object Name,Status; ipconfig
```

Change the server and IP below to match your PC. Server examples: `localhost`, `.\SQLEXPRESS`, `.\MYSERVER`.

```powershell
$server = 'localhost'; $db = 'YncCafe_Dev'; $ip = '192.168.1.10'
```

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Setup-Database.ps1 -Server $server -Database $db
```

Wait for `Database setup completed.` This creates 22 tables and applies both required EF migrations. If the name already exists, do not overwrite it; choose a new `YncCafe_` name for fresh setup. The old database and its records stay separate; automatic old-data migration is not included in master.

If you already have a verified compatible `CoffeeShopDb`, skip the setup command and set `$db = 'CoffeeShopDb'` instead. Do not reuse an unverified old schema.

### 3. Save connection and run (PC + mobile together)

```powershell
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' "Server=$server;Database=$db;Trusted_Connection=True;TrustServerCertificate=True;" --project .\YncCafe\YncCafe.csproj
```

```powershell
dotnet dev-certs https --trust
```

First run with a new database:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Run-Project.ps1 -Server $server -Database $db -LanIP $ip -SeedAdmin
```

Enter your admin name, email and password (at least 12 characters). Both URLs run at the same time:

- PC (Admin/Cashier): https://localhost:7243
- Phone (Customer Ordering): scan the table QR code using `http://YOUR_IP:5080` as its base.

Connect PC and phone to the same private Wi-Fi/network. If blocked, allow inbound TCP 5080 on the private network in Windows Firewall. Use your actual IPv4 address and regenerate QR codes if it changes.

### 4. Daily run

Set `$server`, `$db` and `$ip` again in a new PowerShell window (use the same database and current IP), then run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Run-Project.ps1 -Server $server -Database $db -LanIP $ip
```

No need to create the database or seed the admin again. Stop with Ctrl+C. Open `YncCafe.slnx` for coding and switch to your assigned branch before making changes.

**Note:** Based on master `26057c6`. Fresh setup supports `YncCafe_` names only. Existing compatible `CoffeeShopDb` is supported by the run script. Keep old data backed up; ask the team before transferring records. Do not commit passwords or database backups.
