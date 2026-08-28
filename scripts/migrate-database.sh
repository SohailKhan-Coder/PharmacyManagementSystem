#!/usr/bin/env bash
set -euo pipefail

ENVIRONMENT="${1:-Development}"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
STARTUP_PROJECT="$ROOT/src/PharmacyManagementSystem.Api"
INFRASTRUCTURE_PROJECT="$ROOT/src/PharmacyManagementSystem.Infrastructure"

echo "Applying EF Core migrations for environment: $ENVIRONMENT"

export ASPNETCORE_ENVIRONMENT="$ENVIRONMENT"

dotnet ef database update \
  --project "$INFRASTRUCTURE_PROJECT" \
  --startup-project "$STARTUP_PROJECT"

echo "Migrations applied successfully."
