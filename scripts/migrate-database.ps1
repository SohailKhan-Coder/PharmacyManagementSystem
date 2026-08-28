param(
    [ValidateSet("Development", "Production")]
    [string]$Environment = "Development"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$startupProject = Join-Path $root "src/PharmacyManagementSystem.Api"
$infrastructureProject = Join-Path $root "src/PharmacyManagementSystem.Infrastructure"

Write-Host "Applying EF Core migrations for environment: $Environment"

$env:ASPNETCORE_ENVIRONMENT = $Environment

dotnet ef database update `
    --project $infrastructureProject `
    --startup-project $startupProject

if ($LASTEXITCODE -ne 0) {
    throw "Database migration failed with exit code $LASTEXITCODE."
}

Write-Host "Migrations applied successfully."
