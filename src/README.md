# VitacoreRunBot

Telegram bot (Worker Service on .NET 8) with EF Core + PostgreSQL + Quartz.

## Quick start (Docker Compose)

1. Create env file:
   - Copy `.env.example` to `.env`.
2. Fill required variable in `.env`:
   - `BOT_TOKEN`
3. Start services:
   - `docker compose up -d`
4. Check status:
   - `docker compose ps`
5. Follow bot logs:
   - `docker compose logs -f bot`

## Environment variables

Main variables used by `docker-compose.yml`:
- `BOT_TOKEN` (required)
- `BOT_SUPER_ADMIN_ID` (optional, default `0`)
- `BOT_SUPER_ADMIN_USERNAME` (optional)
- `BOT_TIMEZONE` (optional, default `UTC`)
- `POSTGRES_DB` (optional, default `vitacore_run_bot`)
- `POSTGRES_USER` (optional, default `postgres`)
- `POSTGRES_PASSWORD` (optional)
- `POSTGRES_PORT_HOST` (optional, default `5433`)

## Local run without Docker

Use standard .NET environment variable mapping:
- `ConnectionStrings__Postgres`
- `Bot__Token`
- `Bot__SuperAdminTelegramId`
- `Bot__SuperAdminUsername`
- `Bot__InputTimeZoneId`

Example PowerShell session:

```powershell
$env:ConnectionStrings__Postgres = "Host=localhost;Port=5432;Database=vitacore_run_bot_dev;Username=postgres;Password=postgres"
$env:Bot__Token = "replace_with_real_telegram_bot_token"
$env:Bot__InputTimeZoneId = "UTC"
dotnet run --project .\VitacoreRunBot.csproj
```

## Security note

If any real token/password was previously committed, rotate credentials and invalidate the old token.

## Automatic production deploy (GitHub Actions)

This repository now includes a CI/CD workflow at `.github/workflows/deploy-prod.yml`.

How it works:
- On push to `main`, GitHub Actions builds Docker image and pushes it to GHCR.
- Then it connects to your server over SSH and runs deploy commands.
- Bot container is recreated from the new image tag.

### 1) Prepare server once

1. Clone repository on the production server.
2. Create `.env` from `.env.example` and set real values (`BOT_TOKEN`, DB password, etc.).
3. Make sure Docker + Docker Compose plugin are installed.
4. Run first start manually:
   - `BOT_IMAGE=ghcr.io/<owner>/<repo>:latest docker compose -f docker-compose.prod.yml up -d`

### 2) Configure GitHub repository secrets

Required GitHub Actions secrets:
- `PROD_HOST` - production server hostname/IP.
- `PROD_USER` - SSH username.
- `PROD_SSH_KEY` - private SSH key (PEM/OpenSSH) with access to server.
- `PROD_PORT` - SSH port (usually `22`).
- `PROD_APP_PATH` - absolute path on server where repo is cloned.
- `GHCR_USERNAME` - username that can pull GHCR image on server.
- `GHCR_TOKEN` - token with `read:packages` for GHCR pull.

### 3) Trigger deploy

- Push to `main` branch, or
- Start workflow manually via `workflow_dispatch`.

The deploy step runs:
- `docker compose -f docker-compose.prod.yml pull bot`
- `docker compose -f docker-compose.prod.yml up -d bot`

If you want blue-green/canary deploy later, this setup can be extended without changing application code.
