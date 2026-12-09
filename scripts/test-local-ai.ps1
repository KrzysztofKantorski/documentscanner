param(
    [string]$Message = "Napisz krótkie podsumowanie: Azure OpenAI pozwala aplikacji korzystać z modeli językowych."
)

$ErrorActionPreference = "Stop"

$body = @{
    message = $Message
} | ConvertTo-Json -Compress

$response = Invoke-RestMethod `
    -Uri "http://localhost:5062/api/chat" `
    -Method Post `
    -ContentType "application/json" `
    -Body $body

Write-Output $response.reply
