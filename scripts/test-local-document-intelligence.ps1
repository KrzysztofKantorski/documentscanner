param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$File
)

$ErrorActionPreference = "Stop"

$fileItem = Get-Item -LiteralPath $File -ErrorAction Stop
if ($fileItem.PSIsContainer) {
    throw "File '$File' is a directory."
}
if ($fileItem.Length -eq 0) {
    throw "File '$File' is empty."
}

$client = $null
$form = $null
$fileStream = $null
$response = $null

try {
    Add-Type -AssemblyName System.Net.Http
    $client = New-Object System.Net.Http.HttpClient
    $form = New-Object System.Net.Http.MultipartFormDataContent
    $fileStream = [System.IO.File]::OpenRead($fileItem.FullName)
    $fileContent = New-Object System.Net.Http.StreamContent($fileStream)
    $form.Add($fileContent, "file", $fileItem.Name)

    $response = $client.PostAsync(
        "http://localhost:5062/api/document-intelligence",
        $form
    ).GetAwaiter().GetResult()
    $responseBody = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()

    if (-not $response.IsSuccessStatusCode) {
        throw "API returned HTTP $([int]$response.StatusCode). Response: $responseBody"
    }

    Write-Output $responseBody
}
finally {
    if ($response) {
        $response.Dispose()
    }
    if ($form) {
        $form.Dispose()
    }
    if ($fileStream) {
        $fileStream.Dispose()
    }
    if ($client) {
        $client.Dispose()
    }
}
