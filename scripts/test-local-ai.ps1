param(
    [string]$Message = "Napisz krótkie podsumowanie: Azure OpenAI pozwala aplikacji korzystać z modeli językowych."
)

$ErrorActionPreference = "Stop"

$body = @{
    message = $Message
} | ConvertTo-Json -Compress

try {
    $response = Invoke-RestMethod `
        -Uri "http://localhost:5062/api/chat" `
        -Method Post `
        -ContentType "application/json; charset=utf-8" `
        -Body ([System.Text.Encoding]::UTF8.GetBytes($body))

    Write-Output $response.reply
}
catch {
    $httpResponse = $_.Exception.Response
    if (-not $httpResponse) {
        throw
    }

    if ($httpResponse -is [System.Net.Http.HttpResponseMessage]) {
        $statusCode = [int]$httpResponse.StatusCode
        $responseBody = $httpResponse.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    }
    else {
        $statusCode = [int]$httpResponse.StatusCode
        $stream = $httpResponse.GetResponseStream()
        $reader = New-Object System.IO.StreamReader($stream)
        try {
            $responseBody = $reader.ReadToEnd()
        }
        finally {
            $reader.Dispose()
        }
    }

    throw "API returned HTTP $statusCode. Response: $responseBody"
}
