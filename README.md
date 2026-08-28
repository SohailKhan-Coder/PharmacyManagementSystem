# Pharmacy Management System API

Production-ready ASP.NET Core Web API for pharmacy operations: inventory (FEFO batch tracking), purchases, POS sales, returns, reporting, audit logging, and role-based access control.

## Solution structure

| Project | Purpose |
|---------|---------|
| `PharmacyManagementSystem.Api` | HTTP API, middleware, Swagger (Development only) |
| `PharmacyManagementSystem.Application` | Use cases, DTOs, validators, service interfaces |
| `PharmacyManagementSystem.Domain` | Entities and domain constants |
| `PharmacyManagementSystem.Infrastructure` | EF Core, Identity, JWT, SQL Server, audit |
| `PharmacyManagementSystem.UnitTests` | Unit tests |
| `PharmacyManagementSystem.IntegrationTests` | API integration tests |

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB for local dev, full SQL Server for production)
- [EF Core CLI tools](https://learn.microsoft.com/ef/core/cli/dotnet): `dotnet tool install --global dotnet-ef`

Optional:

- Docker Desktop (for containerized demo/production-style deployment)

## Quick start (local development)

### 1. Clone and restore

```powershell
git clone <repository-url>
cd PharmacyManagementSystem
dotnet restore
```

### 2. Configure secrets (required)

**Do not commit passwords, JWT secrets, or production connection strings to Git.**

Choose one approach for local development:

#### Option A — User secrets (recommended)

```powershell
cd src/PharmacyManagementSystem.Api
dotnet user-secrets set "Jwt:Secret" "YourLocalDevSecretAtLeast32CharactersLong!"
dotnet user-secrets set "Seed:SuperAdminPassword" "YourStrongDevPassword123!"
```

#### Option B — Local JSON override

```powershell
copy src\PharmacyManagementSystem.Api\appsettings.Development.local.json.example `
     src\PharmacyManagementSystem.Api\appsettings.Development.local.json
```

Edit `appsettings.Development.local.json` with your local values. This file is gitignored.

### 3. Create and migrate the database

Default development connection uses SQL Server LocalDB (`PharmacyManagementDb`).

```powershell
.\scripts\migrate-database.ps1
```

Or manually:

```powershell
dotnet ef database update `
  --project src/PharmacyManagementSystem.Api/../PharmacyManagementSystem.Infrastructure `
  --startup-project src/PharmacyManagementSystem.Api
```

### 4. Run the API

```powershell
dotnet run --project src/PharmacyManagementSystem.Api
```

- HTTP: `http://localhost:5272`
- HTTPS profile: `https://localhost:7077`
- Swagger UI (Development only): root URL when using the `https` launch profile

On first run in Development, roles and a SuperAdmin user are seeded when `Seed:Enabled` is true. Override credentials via user secrets or local config — never use default passwords in production.

### 5. Run tests

```powershell
dotnet test
```

Integration tests require LocalDB and use `PharmacyManagementTestDb`.

## Database setup

### Development (LocalDB)

Default connection in `appsettings.Development.json`:

```
Server=(localdb)\mssqllocaldb;Database=PharmacyManagementDb;Trusted_Connection=True;...
```

Ensure LocalDB is installed (included with Visual Studio or SQL Server Express).

### Production (SQL Server)

1. Provision SQL Server (on-premises, Azure SQL, or managed instance).
2. Create a dedicated login with least privilege (see [Production security](#production-security)).
3. Set the connection string via environment variable:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=YOUR_SERVER;Database=PharmacyManagementDb;User Id=pharmacy_app;Password=***;Encrypt=True;TrustServerCertificate=False;MultipleActiveResultSets=true"
```

Never store this value in committed configuration files.

## Migrations

Migrations live in `src/PharmacyManagementSystem.Infrastructure/Data/Migrations/`.

| Migration | Description |
|-----------|-------------|
| `InitialIdentity` | ASP.NET Identity, users, roles |
| `AddPharmacyMasterData` | Categories, companies, suppliers, customers |
| `AddMedicineAndBatchManagement` | Medicines and batches |
| `AddPurchaseAndInventory` | Purchases and inventory history |
| `AddSalesAndFefo` | Sales/POS and FEFO allocation |
| `AddPurchaseAndSalesReturns` | Purchase and sales returns |
| `AddAuditLogging` | Audit log table |

### Apply migrations

**Development:**

```powershell
.\scripts\migrate-database.ps1
```

**Production (recommended — run as a deployment step, not at app startup):**

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ConnectionStrings__DefaultConnection = "<your-production-connection-string>"
$env:JWT_SECRET = "<your-production-jwt-secret>"

.\scripts\migrate-database.ps1 -Environment Production
```

### Migration strategy

| Environment | Recommended approach |
|-------------|---------------------|
| Development | `dotnet ef database update` or `scripts/migrate-database.ps1` |
| CI/CD | Run migration script before deploying new API version |
| Production | Dedicated migration job or release pipeline step |
| Docker demo | Set `Database__ApplyMigrationsOnStartup=true` (see `.env.example`) |

`Database:ApplyMigrationsOnStartup` is **disabled by default** in production config. Enable only for demos or single-container deployments where no separate migration job exists.

### Create a new migration

```powershell
dotnet ef migrations add YourMigrationName `
  --project src/PharmacyManagementSystem.Infrastructure `
  --startup-project src/PharmacyManagementSystem.Api `
  --output-dir Data/Migrations
```

## Production configuration

Set `ASPNETCORE_ENVIRONMENT=Production` (or `Staging`) and provide configuration via environment variables or a secure secret store (Azure Key Vault, AWS Secrets Manager, etc.).

### Environment separation

| Environment | Config file | Seed / dev credentials | Swagger | HTTPS redirect |
|-------------|-------------|--------------------------|---------|----------------|
| Development | `appsettings.Development.json` | Dev SuperAdmin seeded locally | Enabled | Optional (HTTP profile) |
| Testing | `appsettings.Testing.json` | Test seed for integration tests | Disabled | Disabled |
| Staging | `appsettings.Staging.json` | **Disabled** — no dev account | Disabled | Enabled |
| Production | `appsettings.Production.json` | **Disabled** — create admin manually | Disabled | Enabled |

Staging and production startup **fail fast** when required secrets, CORS origins, or HTTPS MVC API URLs are missing. The development account (`superadmin@pharmacy.local`) is never seeded outside Development/Testing.

### Required environment variables

| Variable | Description |
|----------|-------------|
| `ConnectionStrings__DefaultConnection` | SQL Server connection string (no LocalDB) |
| `JWT_SECRET` | Signing key, minimum 32 characters |
| `Cors__AllowedOrigins__0` | Allowed front-end origin (add `__1`, `__2`, … for more) |

### Optional environment variables

| Variable | Description |
|----------|-------------|
| `JWT_ISSUER` | JWT issuer (default: `PharmacyManagementSystem`) |
| `JWT_AUDIENCE` | JWT audience (default: `PharmacyManagementSystemClients`) |
| `Database__ApplyMigrationsOnStartup` | `true` to migrate on startup (not recommended for production) |
| `Https__RedirectionEnabled` | Set `false` when TLS terminates at reverse proxy |
| `Seed__Enabled` | `true` only for initial bootstrap; disable after first admin exists |
| `Seed__SuperAdminEmail` | Initial admin email when seeding |
| `Seed__SuperAdminPassword` | Initial admin password when seeding |

Production startup validates that connection string, JWT secret, and CORS origins are configured. Missing values cause the application to fail fast.

### HTTPS

- **Direct hosting (IIS/Kestrel with certificate):** keep `Https:RedirectionEnabled=true` and bind HTTPS in hosting config.
- **Behind reverse proxy (nginx, IIS ARR, load balancer):** terminate TLS at the proxy, set `Https__RedirectionEnabled=false`, and configure forwarded headers (`X-Forwarded-Proto`). The API enables HSTS and forwarded headers in Production.

### CORS

Configure explicit origins in production — wildcards are not used.

```powershell
$env:Cors__AllowedOrigins__0 = "https://pos.your-pharmacy.com"
$env:Cors__AllowedOrigins__1 = "https://admin.your-pharmacy.com"
```

### JWT

- Access tokens expire per `Jwt:AccessTokenExpirationMinutes` (default 60).
- Use a cryptographically random secret of at least 32 characters.
- Rotate secrets periodically; plan for token invalidation on rotation (refresh tokens not yet implemented).

### Logging

Production uses structured JSON console logging (`appsettings.Production.json`). Forward logs to your platform (Application Insights, ELK, CloudWatch, etc.) via the host environment.

### Health checks

| Endpoint | Purpose |
|----------|---------|
| `GET /health/live` | Process liveness (no dependency checks) |
| `GET /health/ready` | Readiness including SQL Server connectivity |

Use `/health/ready` for load balancer and orchestrator health probes.

### Swagger / OpenAPI

Swagger is registered and enabled **only in Development**. It is not exposed in Production or Testing.

## Docker deployment

Docker provides a reference deployment with SQL Server Express and the API. **Not deployed automatically** — run manually when ready.

### 1. Configure environment

```powershell
copy .env.example .env
# Edit .env — set MSSQL_SA_PASSWORD and JWT_SECRET
```

### 2. Build and run

```powershell
docker compose up --build
```

- API: `http://localhost:8080`
- Health: `http://localhost:8080/health/ready`

For production, use managed SQL Server, strong secrets, `Seed__Enabled=false`, and run migrations via CI/CD instead of relying on startup migration.

## Backup and restore

### SQL Server backup (full)

```sql
BACKUP DATABASE PharmacyManagementDb
TO DISK = N'C:\Backups\PharmacyManagementDb_Full.bak'
WITH FORMAT, INIT, COMPRESSION, STATS = 10;
```

### Restore

```sql
USE master;
ALTER DATABASE PharmacyManagementDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE;

RESTORE DATABASE PharmacyManagementDb
FROM DISK = N'C:\Backups\PharmacyManagementDb_Full.bak'
WITH REPLACE, STATS = 10;

ALTER DATABASE PharmacyManagementDb SET MULTI_USER;
```

### Operational guidance

- Schedule automated full backups (daily minimum) and transaction log backups for production workloads.
- Test restore procedures regularly on a non-production server.
- Store backups off-site with encryption at rest.
- Document RPO/RTO targets with the pharmacy customer.
- Before major upgrades, take a manual backup and verify migration scripts in staging.

## API overview

Base path: `/api`

| Area | Endpoints |
|------|-----------|
| Auth | `POST /api/auth/login`, `POST /api/auth/register` |
| Users | `GET/PUT /api/users`, role management |
| Master data | Categories, companies, suppliers, customers |
| Inventory | Medicines, batches, purchases, sales (FEFO) |
| Returns | Purchase returns, sales returns |
| Reports | Dashboard and reporting (role-restricted) |
| Audit | `GET /api/auditlogs` (Admin+) |

Authenticate with `Authorization: Bearer <token>` after login.

## Production security checklist

- [ ] Unique strong `JWT_SECRET` stored in secret manager
- [ ] SQL login with least privilege (not `sa`)
- [ ] TLS enabled end-to-end
- [ ] CORS limited to known front-end origins
- [ ] `Seed:Enabled=false` after initial admin creation
- [ ] Default/dev credentials removed or changed
- [ ] Rate limiting reviewed for expected traffic
- [ ] Health endpoints monitored; consider network restriction
- [ ] Audit log retention policy defined
- [ ] Regular backups and tested restore

## Secret protection

The following are **gitignored** and must not be committed:

- `.env`, `.env.local`
- `appsettings.*.local.json`, `appsettings.Local.json`
- `secrets.json`, `*.pfx`
- `docker-compose.override.yml`

Use `.env.example` and `appsettings.Development.local.json.example` as templates only.

## Troubleshooting

| Issue | Resolution |
|-------|------------|
| `JWT secret must be at least 32 characters` | Set `JWT_SECRET` or `Jwt:Secret` via user secrets / local config |
| Production validation failed | Set connection string, JWT secret, and CORS origins |
| EF migration errors | Verify SQL connectivity and permissions; check pending migrations with `dotnet ef migrations list` |
| Integration tests fail | Ensure LocalDB is available and test DB can be created |
| 429 Too Many Requests | Rate limiting active; adjust limits in config for load testing |

## License

Proprietary — configure licensing terms before commercial distribution.
