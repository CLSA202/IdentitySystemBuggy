# Enterprise Identity & Access Management System

A full-featured identity provider built with ASP.NET Core 8, JWT authentication, RBAC, and audit logging.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8)

## Installation & Running

```bash
dotnet restore
dotnet run
```

## Environment Variables

| Variable | Description |
|---|---|
| `ASPNETCORE_URLS` | Listening URL(s) |
| `ASPNETCORE_ENVIRONMENT` | Runtime environment |

## API Endpoints

| Method | Path | Auth | Description |
|---|---|---|---|
| GET | /health | No | Health check |
| POST | /api/users/register | No | Register new user |
| POST | /api/auth/login | No | Login and get token |
| GET | /api/users/me | Bearer | Current user info |
| GET | /api/roles | Bearer | List roles |
