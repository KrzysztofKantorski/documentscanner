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
