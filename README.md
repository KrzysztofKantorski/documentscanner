# Document Scanner

## Local PostgreSQL

You need Docker Desktop with Docker Compose.

1. Copy `.env.example` to `.env` (`Copy-Item .env.example .env` in PowerShell, or `cp .env.example .env` in Bash).
2. Replace `POSTGRES_PASSWORD` in `.env` with a local password. Do not commit `.env`.
3. Start PostgreSQL with `docker compose up -d`.
4. Check startup with `docker compose ps` or `docker compose exec db pg_isready -U documentscanner`.

The database is available to an API running on your host at `localhost:5432`:

```text
Host=localhost;Port=5432;Database=documentscanner;Username=documentscanner;Password=<POSTGRES_PASSWORD>
```

A service running in the same Compose project should use `Host=db` instead of `Host=localhost`.

Configure the API connection string in User Secrets (replace the password with the value from `.env`):

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=documentscanner;Username=documentscanner;Password=replace-with-your-local-password" --project .\backend\DocumentScanner.API\DocumentScanner.API.csproj
```

## Database migrations

After PostgreSQL is running and the API connection string is configured, start the API:

```powershell
dotnet run --project .\backend\DocumentScanner.API\DocumentScanner.API.csproj
```

On startup, the API applies pending EF Core migrations before serving requests. `InitialCreate` creates the `Applications` and `ApplicationIdempotencyRecords` tables, so no separate database-update command is needed for a fresh database.

For future schema changes, create a migration in Visual Studio's Package Manager Console and commit the generated files:

```powershell
Add-Migration AddFeatureName -Project DocumentScanner.Infrastructure -StartupProject DocumentScanner.API -Context ApplicationDbContext -OutputDir Persistence\Migrations
```

The API applies that migration on its next startup.

Stop the container with `docker compose down`. The `pgdata` volume keeps the database between restarts. `docker compose down -v` also deletes that data.
