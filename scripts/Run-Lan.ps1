param(
    [Parameter(Mandatory=$true)][ipaddress]$LanIP,
    [string]$Server,
    [string]$Database,
    [switch]$SeedAdmin
)
$ErrorActionPreference = 'Stop'
if ($LanIP.AddressFamily -ne 'InterNetwork' -or $LanIP.IPAddressToString -notmatch '^(10\.|192\.168\.|172\.(1[6-9]|2[0-9]|3[01])\.)') { throw 'Use the PC private IPv4 address on the trusted Wi-Fi network.' }
if (($Server -and !$Database) -or ($Database -and !$Server)) { throw 'Supply both Server and Database or use existing configuration.' }
$keys = @('ASPNETCORE_ENVIRONMENT','DOTNET_ENVIRONMENT','ASPNETCORE_HTTPS_PORT','QrOrdering__BaseUrl','QrOrdering__AllowLocalHttp','ConnectionStrings__DefaultConnection','InitialAdmin__FullName','InitialAdmin__Email','InitialAdmin__Password')
$old = @{}
foreach ($k in $keys) { $old[$k]=[Environment]::GetEnvironmentVariable($k,'Process') }
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    if ($Server) {
        $cs = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
        $cs['Data Source']=$Server
        $cs['Initial Catalog']=$Database
        $cs['Integrated Security']=$true
        $cs['TrustServerCertificate']=$true
        $env:ConnectionStrings__DefaultConnection=$cs.ConnectionString
    }
    $env:ASPNETCORE_ENVIRONMENT='Development'
    $env:DOTNET_ENVIRONMENT='Development'
    $env:ASPNETCORE_HTTPS_PORT='7243'
    $env:QrOrdering__BaseUrl="http://$($LanIP.IPAddressToString):5080"
    $env:QrOrdering__AllowLocalHttp='true'
    if ($SeedAdmin) {
        $env:InitialAdmin__FullName=Read-Host 'First admin name'
        $env:InitialAdmin__Email=Read-Host 'First admin email'
        $secure=Read-Host 'First admin password (12+ characters)' -AsSecureString
        $env:InitialAdmin__Password=([System.Net.NetworkCredential]::new('', $secure)).Password
        if ($env:InitialAdmin__Password.Length -lt 12) { throw 'Password too short.' }
    }
    Write-Host "Admin https://localhost:7243   QR $env:QrOrdering__BaseUrl"
    dotnet run --project .\YncCafe\YncCafe.csproj --no-launch-profile --urls "$($env:QrOrdering__BaseUrl);https://localhost:7243"
    if ($LASTEXITCODE -ne 0) { throw 'Server stopped with an error.' }
} finally {
    foreach ($k in $keys) { [Environment]::SetEnvironmentVariable($k,$old[$k],'Process') }
    Pop-Location
}
