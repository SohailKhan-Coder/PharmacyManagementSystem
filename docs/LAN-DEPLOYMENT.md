# LAN / Multi-Computer Deployment Guide

This guide describes how to run the Pharmacy Management System across multiple computers on a local area network (LAN).

## Architecture

```
             SQL Server (Database Server)
                     |
              API Server (Computer 1)
          /           |            \
     POS PC 1     POS PC 2      Admin PC
   (Pharmacist)   (Cashier)    (Browser)
```

**Important rules:**

- Only the **API server** connects directly to SQL Server.
- POS and admin computers run the **MVC web app** and communicate with the API over HTTP/HTTPS.
- Client PCs must **never** connect directly to SQL Server.

## Server Computer (API + Database)

### 1. Install SQL Server

- Install SQL Server on the server machine or a dedicated database server on the LAN.
- Create the database and application login with least-privilege permissions.
- Enable TCP/IP in SQL Server Configuration Manager if remote SQL access is required (API server only).

### 2. Configure the API

Set environment variables or `appsettings.Production.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=DB-SERVER\\SQLEXPRESS;Database=PharmacyManagementDb;User Id=PharmacyApp;Password=***;TrustServerCertificate=True"
  },
  "Cors": {
    "AllowedOrigins": [
      "http://192.168.1.20:5273",
      "https://192.168.1.20:7077"
    ]
  },
  "Https": {
    "RedirectionEnabled": true
  }
}
```

Run the API bound to all interfaces:

```bash
dotnet PharmacyManagementSystem.Api.dll --urls "http://0.0.0.0:5272;https://0.0.0.0:7077"
```

### 3. Firewall (API Server)

Allow inbound:

| Port | Protocol | Purpose |
|------|----------|---------|
| 5272 | TCP | API HTTP (dev/LAN testing) |
| 7077 | TCP | API HTTPS (recommended production) |
| 1433 | TCP | SQL Server (API server to DB only) |

Do **not** expose SQL Server port 1433 to client PCs.

## Client Computers (MVC / POS / Admin)

### Configure MVC to API connection

```json
{
  "Api": {
    "BaseUrl": "http://192.168.1.10:5272"
  }
}
```

Environment variable: `Api__BaseUrl=http://192.168.1.10:5272`

Replace `192.168.1.10` with the API server LAN IP. Do not use `localhost` on client machines.

## Security Checklist

- SQL Server accessible only from API server IP
- Windows Firewall blocks SQL port from client subnet
- HTTPS enabled for production API and MVC
- JWT secret in environment variable (`JWT_SECRET`)
- Regular database backups on server

## Health Monitoring

- API: `GET http://<api-server>:5272/health/ready`
- Admin UI: `/SystemHealth`

## Troubleshooting

| Symptom | Check |
|---------|-------|
| Server temporarily unavailable on POS | API running? `Api:BaseUrl` correct? Firewall? |
| Login fails on client | API reachable? CORS/JWT configured? |
| Slow barcode scan | Network latency; API and DB on same LAN segment |
