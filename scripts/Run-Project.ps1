param([string]$Server='localhost',[string]$Database='YncCafe_Dev',[string]$LanIP,[switch]$SeedAdmin)
$ErrorActionPreference='Stop'
Set-Location (Join-Path $PSScriptRoot '..')
if ($Database -notmatch '^(CoffeeShopDb|YncCafe_[A-Za-z0-9_]{1,100})$' -or $Server -match '[;"\r\n]') { throw 'Invalid database or server' }
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:ASPNETCORE_HTTPS_PORT='7243'
$env:ConnectionStrings__DefaultConnection="Server=$Server;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True;"
$urls='https://localhost:7243'
$env:QrOrdering__AllowLocalHttp='false'
if ($LanIP) {
  if ($LanIP -notin @(Get-NetIPAddress -AddressFamily IPv4 | Select-Object -ExpandProperty IPAddress)) { throw 'IP must belong to this PC' }
  $env:QrOrdering__BaseUrl="http://${LanIP}:5080"
  $env:QrOrdering__AllowLocalHttp='true'
  $urls="http://${LanIP}:5080;$urls"
}
try {
  if ($SeedAdmin) {
    $env:InitialAdmin__FullName=Read-Host 'Admin full name'
    $env:InitialAdmin__Email=Read-Host 'Admin email'
    $secure=Read-Host 'New admin password (at least 12 characters)' -AsSecureString
    if ($secure.Length -lt 12) { throw 'Password too short' }
    $env:InitialAdmin__Password=[System.Net.NetworkCredential]::new('', $secure).Password
  } else { $env:InitialAdmin__Password='' }
  Write-Host $urls
  dotnet run --project 'YncCafe/YncCafe.csproj' --no-launch-profile --urls $urls
  if ($LASTEXITCODE -ne 0) { throw 'Application exited with an error' }
} finally { Remove-Item Env:InitialAdmin__Password -ErrorAction SilentlyContinue; Remove-Variable secure -ErrorAction SilentlyContinue }

