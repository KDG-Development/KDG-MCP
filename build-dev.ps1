# PowerShell script for building development packages with dynamic timestamps

# Generate dynamic timestamp
$timestamp = Get-Date -Format "yyyyMMddHHmmss"
$version = "1.0.0-dev-$timestamp"

Write-Host "Building development package with version: $version" -ForegroundColor Green

# Build the package
dotnet pack --configuration Debug --output ./packages -p:Version=$version

Write-Host "Package created: KDG.MCP.$version.nupkg" -ForegroundColor Green
