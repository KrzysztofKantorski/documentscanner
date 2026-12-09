# Backend — lokalny test Azure OpenAI

Lokalny endpoint testowy `POST /api/chat` wysyła pojedynczą wiadomość do Azure OpenAI przez v1 API i zwraca odpowiedź. Używa Microsoft Entra ID z zakresem `https://ai.azure.com/.default`. Jest dostępny tylko w środowisku `Development`; nie przechowuje historii rozmowy ani nie przyjmuje CV.

## Konfiguracja lokalna

Jednorazowo, po nadaniu Twojemu kontu roli `Cognitive Services OpenAI User`, uruchom z katalogu repozytorium:

```sh
./scripts/setup-local-ai.sh
```

W Windows PowerShell użyj:

```powershell
.\scripts\setup-local-ai.ps1
```

Skrypt loguje do Azure CLI, jeśli nie ma aktywnej sesji, wybiera subskrypcję i sprawdza, czy deployment `gpt-5.4-mini` został utworzony przez Terraform i ma stan `Succeeded`. Dopiero wtedy zapisuje lokalne User Secrets. Nie tworzy zasobów ani nie nadaje ról. Ustawienia zostają zapisane na tym komputerze.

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
