# YncCafe — Team Setup Guide

## Requirements
Windows, Git, .NET 10 SDK (or compatible newer SDK), SQL Server, SQLCMD, and optionally SSMS. Use Windows authentication with permission to create a local database. The repository name remains Coffee-Shop-Management-System.

## Update an existing clone
Close Visual Studio. From the repository root run `git status`. Preserve local changes before switching; do not reset or force pull. Run `git fetch origin`, `git switch development`, then `git pull --ff-only origin development`. If the branch is not local, use `git switch --track origin/development`. For a new clone use `git clone https://github.com/Ye89-cpu/Coffee-Shop-Management-System.git` and enter the cloned folder.

## First-time setup
Run each command separately from the repository root. Stop on errors.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Check-Environment.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Setup-Database.ps1 -Server localhost -Database YncCafe_Dev
dotnet dev-certs https --trust
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Run-Project.ps1 -Server localhost -Database YncCafe_Dev -SeedAdmin
```

For SQL Express use `-Server '.\SQLEXPRESS'`; for a named instance use its actual name. Use the same server and database in both scripts. Enter a private password of at least 12 characters when prompted. Open https://localhost:7243 and sign in. Seeding does not reset an existing admin password.

The setup creates a new database only, applies the authentication migration, executes the baseline business schema inside a transaction, and applies the business migration. Expected: 22 tables, two migration histories, Admin and Cashier roles. Never rerun the schema on an existing database. If setup fails, retain the failed database for inspection and choose a new test name only after diagnosing the error. No database is automatically deleted.

## Daily run
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Run-Project.ps1 -Server localhost -Database YncCafe_Dev
```

For phone QR testing, find the active LAN IPv4 address with `ipconfig` and add `-LanIP 192.168.100.5` (replace with your own IP). Use a trusted private network and allow TCP 5080 in the firewall only if needed. Customer QR routes use HTTP locally; staff authentication uses HTTPS. Stop with Ctrl+C.

## Team workflow
Work on your assigned branch, commit changes, and submit a pull request to development. Test before merging into master. Do not commit passwords, user secrets or local connection credentials. Keep BusinessSchema.sql fixed at the business baseline; use subsequent EF migrations for schema changes. ApplicationDbContext is not registered in the current Program.cs and is not part of this setup.

## Limitations
The manual fresh setup was verified on the team leader's PC; these automation scripts still need a Windows smoke test. The table count is specific to the current baseline. Sample business data is not included. Custom database objects outside the EF model have not been compared with the original database.
