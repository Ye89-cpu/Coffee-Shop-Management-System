# Windows PowerShell 5.1. Run only on a trusted demo LAN, from the project root.
[CmdletBinding()]
param([string]$ServerIP, [ValidateRange(1024,65535)][int]$Port = 7243)
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'YncCafe\YncCafe.csproj'
if (-not (Test-Path -LiteralPath $project)) { throw 'Extract this script next to the YncCafe folder.' }
$addresses = @(Get-NetIPAddress -AddressFamily IPv4 -AddressState Preferred | Where-Object {
    $_.IPAddress -match '^(10\.|192\.168\.|172\.(1[6-9]|2[0-9]|3[01])\.)'
})
if (-not $ServerIP) {
    $wifi = @($addresses | Where-Object { $_.InterfaceAlias -eq 'Wi-Fi' })
    if ($wifi.Count -ne 1) { throw 'Use ipconfig, then run this script with -ServerIP followed by the Wi-Fi IPv4 address.' }
    $ServerIP = $wifi[0].IPAddress
}
if ($ServerIP -notin $addresses.IPAddress) { throw 'Use a private LAN IP assigned to this server.' }
if (-not (Get-Command mkcert -ErrorAction SilentlyContinue)) { throw 'Install mkcert first and set up its CA on this server.' }
$ca = & mkcert -CAROOT
if ($LASTEXITCODE -ne 0 -or -not $ca) { throw 'Cannot find the local CA.' }
$root = Join-Path $ca 'rootCA.pem'
if (-not (Test-Path -LiteralPath $root)) { throw 'Set up mkcert on this computer first. The demo phone must trust the same public CA.' }
$folder = Join-Path $env:USERPROFILE 'YncCafeCertificates'
New-Item -Path $folder -ItemType Directory -Force | Out-Null
$pfx = Join-Path $folder ("ync-mobile-" + $ServerIP + "-" + [guid]::NewGuid().ToString("N") + ".pfx")
$vars = @('ASPNETCORE_ENVIRONMENT','DOTNET_ENVIRONMENT','ASPNETCORE_HTTPS_PORT','QrOrdering__BaseUrl','QrOrdering__AllowLocalHttp','Kestrel__Certificates__Default__Path','Kestrel__Certificates__Default__Password')
$old = @{}
foreach ($key in $vars) { $old[$key] = [Environment]::GetEnvironmentVariable($key,'Process') }
try {
    & mkcert -pkcs12 -p12-file $pfx localhost 127.0.0.1 $ServerIP
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $pfx)) { throw 'Could not generate the HTTPS certificate.' }
    $env:DOTNET_ENVIRONMENT = 'Development'
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ASPNETCORE_HTTPS_PORT = "$Port"
    $env:QrOrdering__BaseUrl = "https://${ServerIP}:$Port"
    $env:QrOrdering__AllowLocalHttp = 'false'
    $env:Kestrel__Certificates__Default__Path = $pfx
    $env:Kestrel__Certificates__Default__Password = 'changeit'
    Write-Host "Phone URL: $env:QrOrdering__BaseUrl"
    Write-Host "Trusted demo LAN only. Reprint table QR codes if the URL changed."
    Write-Host "Public CA: $root. Never distribute the private key or PFX."
    & dotnet run --project $project --no-launch-profile --urls "https://localhost:$Port;$env:QrOrdering__BaseUrl"
} finally {
    foreach ($key in $vars) { [Environment]::SetEnvironmentVariable($key,$old[$key],'Process') }
    if (Test-Path -LiteralPath $pfx) { Remove-Item -LiteralPath $pfx -Force }
}
