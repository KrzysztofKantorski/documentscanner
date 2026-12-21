# Document Scanner

## Lokalny PostgreSQL

Potrzebujesz Docker Desktop z Docker Compose.

1. Skopiuj `.env.example` do `.env` (`Copy-Item .env.example .env` w PowerShellu lub `cp .env.example .env` w Bashu).
2. Zastąp `POSTGRES_PASSWORD` w pliku `.env` lokalnym hasłem. Nie commituj pliku `.env`.
3. Uruchom PostgreSQL poleceniem `docker compose up -d`.
4. Sprawdź poprawność uruchomienia poleceniem `docker compose ps` lub `docker compose exec db pg_isready -U documentscanner`.

Baza danych jest dostępna dla API uruchomionego na Twoim hoście pod adresem `localhost:5432`:

```text
Host=localhost;Port=5432;Database=documentscanner;Username=documentscanner;Password=<POSTGRES_PASSWORD>
```

Usługa uruchomiona w tym samym projekcie Compose powinna używać `Host=db` zamiast `Host=localhost`.

Skonfiguruj parametry połączenia API w User Secrets (zastąp hasło wartością z pliku `.env`):

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=documentscanner;Username=documentscanner;Password=replace-with-your-local-password" --project .\backend\DocumentScanner.API\DocumentScanner.API.csproj
```

## Migracje bazy danych

Gdy PostgreSQL działa, a parametry połączenia API są skonfigurowane, uruchom API:

```powershell
dotnet run --project .\backend\DocumentScanner.API\DocumentScanner.API.csproj
```

Przy starcie API stosuje oczekujące migracje EF Core, zanim zacznie obsługiwać żądania. Migracja `InitialCreate` tworzy tabele `Applications` i `ApplicationIdempotencyRecords`, więc dla świeżej bazy danych nie jest potrzebne osobne polecenie aktualizacji bazy.

Przy przyszłych zmianach schematu utwórz migrację w Package Manager Console w Visual Studio i zacommituj wygenerowane pliki:

```powershell
Add-Migration AddFeatureName -Project DocumentScanner.Infrastructure -StartupProject DocumentScanner.API -Context ApplicationDbContext -OutputDir Persistence\Migrations
```

API zastosuje tę migrację przy kolejnym uruchomieniu.

Zatrzymaj kontener poleceniem `docker compose down`. Wolumen `pgdata` zachowuje bazę danych między restartami. Polecenie `docker compose down -v` usuwa również te dane.