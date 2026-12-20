$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    dotnet build .\YncCafe\YncCafe.csproj -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Release build failed.' }
    dotnet run --project .\Phase318\Phase318.csproj -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Regression tests failed.' }
    if (Get-Command node -ErrorAction SilentlyContinue) {
        node .\test-cart.cjs
        if ($LASTEXITCODE -ne 0) { throw 'Cart checks failed.' }
        node .\test-catalog.cjs
        if ($LASTEXITCODE -ne 0) { throw 'Catalog checks failed.' }
    } else { Write-Warning 'Node unavailable. JavaScript checks skipped.' }
    dotnet publish .\YncCafe\YncCafe.csproj -c Release --no-build -o .\artifacts\publish
    if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
    Write-Host 'Release checks finished. Run the phone and SQL checks separately.'
} finally { Pop-Location }
