# Backend — lokalny test Azure AI

Lokalne endpointy testowe są dostępne tylko w środowisku `Development`. `POST /api/chat` wysyła pojedynczą wiadomość do Azure OpenAI przez v1 API. `POST /api/document-intelligence` przyjmuje plik w polu formularza `file`, analizuje go modelem `prebuilt-read` i zwraca odczytany tekst.

## Konfiguracja lokalna

Jednorazowo, po nadaniu Twojemu kontu ról `Cognitive Services OpenAI User` i `Cognitive Services User`, uruchom z katalogu repozytorium:

```sh
./scripts/setup-local-ai.sh
```

W Windows PowerShell użyj:

```powershell
.\scripts\setup-local-ai.ps1
```

Skrypt loguje do Azure CLI, jeśli nie ma aktywnej sesji, wybiera subskrypcję, sprawdza deployment OpenAI i pobiera endpoint Document Intelligence. Dopiero wtedy zapisuje lokalne User Secrets. Nie tworzy zasobów ani nie nadaje ról. Ustawienia zostają zapisane na tym komputerze.

## Logowanie administratora (ASP.NET Core Identity)

API używa ASP.NET Core Identity do przechowywania kont i ról w PostgreSQL oraz JWT Bearer do uwierzytelniania żądań. Przy starcie API automatycznie aplikuje migracje EF Core, w tym `AddIdentity`.

Przed uruchomieniem skonfiguruj klucz podpisujący JWT w User Secrets. W Windows PowerShell, z katalogu repozytorium:

```powershell
$bytes = New-Object byte[] 48
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$jwtKey = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "Authentication:Jwt:SigningKey" $jwtKey --project .\backend\DocumentScanner.API\DocumentScanner.API.csproj
$rng.Dispose()
```

Wartości `Authentication:Jwt:Issuer` i `Authentication:Jwt:Audience` mają bezpieczne wartości domyślne w `appsettings.json`. Można je nadpisać konfiguracją środowiska; muszą być takie same przy wystawianiu i walidacji tokenów.

Aby przy pierwszym uruchomieniu utworzyć konto administratora `admin@ds.local` i przypisać mu rolę `Admin`, ustaw lokalne dane seedujące w User Secrets:

```powershell
dotnet user-secrets set "Authentication:AdminSeed:Email" "admin@ds.local" --project .\backend\DocumentScanner.API\DocumentScanner.API.csproj
dotnet user-secrets set "Authentication:AdminSeed:Password" "<wybierz-mocne-haslo>" --project .\backend\DocumentScanner.API\DocumentScanner.API.csproj
```

Seed działa w każdym środowisku tylko wtedy, gdy skonfigurowano **obie** wartości. Tworzy rolę `Admin`, jeśli jej nie ma; tworzy konto tylko wtedy, gdy nie istnieje; nie zmienia hasła istniejącego konta. Ustawia też `EmailConfirmed`, ponieważ logowanie wymaga potwierdzonego adresu. Po pierwszym udanym uruchomieniu usuń oba ustawienia `Authentication:AdminSeed:*`, aby seed nie był aktywny przy kolejnych wdrożeniach. Nie umieszczaj klucza JWT ani hasła administratora w repozytorium.

W Azure App Service ustaw:

| Ustawienie aplikacji | Wartość |
| --- | --- |
| `Authentication__Jwt__SigningKey` | Losowy, tajny klucz o długości co najmniej 32 znaków |
| `Authentication__Jwt__Issuer` | `DocumentScanner` lub uzgodniona własna wartość |
| `Authentication__Jwt__Audience` | `DocumentScanner.API` lub uzgodniona własna wartość |
| `Authentication__AdminSeed__Email` | Konto administratora do jednorazowego utworzenia |
| `Authentication__AdminSeed__Password` | Mocne, tymczasowe hasło dla tego konta |

Przechowuj sekrety w bezpiecznym magazynie (np. Key Vault / referencje Key Vault w App Service), a nie w plikach Terraform ani w repozytorium. Po potwierdzeniu, że seed wykonał się poprawnie, usuń ustawienia `Authentication__AdminSeed__Email` i `Authentication__AdminSeed__Password`.

Logowanie:

```http
POST /api/account/login
Content-Type: application/json

{"email":"admin@ds.local","password":"<haslo-administratora>"}
```

Poprawne dane zwracają identyfikator, nazwę użytkownika, e-mail, role i token JWT. Błędne dane lub niepotwierdzony adres zwracają `401`. W kolejnych żądaniach token przekazuje się w nagłówku `Authorization: Bearer <token>`.

## Uruchomienie lokalne

Przy kolejnych uruchomieniach API nie trzeba ponownie konfigurować User Secrets. Uruchom:

```sh
dotnet run --project backend/DocumentScanner.API/DocumentScanner.API.csproj --launch-profile http
```

API będzie dostępne pod `http://localhost:5062`. W drugim terminalu wyślij testową wiadomość:

```sh
curl http://localhost:5062/api/chat \
  -H "Content-Type: application/json" \
  -d '{"message":"Napisz krótkie podsumowanie: Azure OpenAI pozwala aplikacji korzystać z modeli językowych."}'
```

Odpowiedź ma postać:

```json
{ "reply": "..." }
```

Żeby lokalnie sprawdzić Document Intelligence, wyślij plik:

```sh
./scripts/test-local-document-intelligence.sh ./cv.pdf
```

W Windows PowerShell:

```powershell
.\scripts\test-local-document-intelligence.ps1 .\cv.pdf
```

Skrypty wypisują odpowiedź `{ "content": "..." }`. Analiza używa poświadczeń Azure CLI; konto musi mieć rolę `Cognitive Services User` dla zasobu Document Intelligence. Klucz API nie jest potrzebny.

Do wdrożenia backendu z Windows PowerShell użyj `.\scripts\deploy-backend.ps1`; skrypt Bash to `./scripts/deploy-backend.sh`.

Na Windowsie testową wiadomość wyślesz przez:

```powershell
.\scripts\test-local-ai.ps1
```

Opcjonalnie możesz podać własny tekst:

```powershell
.\scripts\test-local-ai.ps1 -Message "Napisz krótkie podsumowanie o Azure OpenAI."
```

Gdy endpoint lub deployment nie są skonfigurowane, API zwraca `503`. Uwierzytelnienie odbywa się przez poświadczenia Azure CLI; klucz API nie jest potrzebny.
