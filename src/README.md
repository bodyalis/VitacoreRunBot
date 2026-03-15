# VitacoreRunBot

Telegram bot (Worker Service on .NET 8) with EF Core + PostgreSQL + Quartz.

## Configuration model

Project follows 12-factor style configuration:
- Non-sensitive defaults live in `appsettings.json` and `appsettings.Development.json`.
- Sensitive and deployment-specific values are provided via environment variables.
- Do not commit real secrets into repository files.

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
