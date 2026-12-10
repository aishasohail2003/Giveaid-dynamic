$ErrorActionPreference = "Stop"

$projectPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectFile = Join-Path $projectPath "GiveAid.csproj"
$projectXml = Get-Content -LiteralPath $projectFile -Raw
$secretsId = [regex]::Match($projectXml, "<UserSecretsId>(.*?)</UserSecretsId>").Groups[1].Value

if ([string]::IsNullOrWhiteSpace($secretsId)) {
    dotnet user-secrets init --project $projectFile | Out-Null
    $projectXml = Get-Content -LiteralPath $projectFile -Raw
    $secretsId = [regex]::Match($projectXml, "<UserSecretsId>(.*?)</UserSecretsId>").Groups[1].Value
}

$senderEmail = (Read-Host "Enter the Gmail address that will send Give-AID emails").Trim()
if ($senderEmail -notmatch "^[^@\s]+@[^@\s]+\.[^@\s]+$") {
    throw "Enter a valid Gmail address, for example yourname@gmail.com."
}

$securePassword = Read-Host "Enter the 16-character Gmail App Password" -AsSecureString
$passwordPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePassword)
try {
    $appPassword = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($passwordPointer)
}
finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($passwordPointer)
}

$appPassword = (($appPassword -replace "\s", "").ToLowerInvariant())
if ($appPassword -notmatch "^[a-z]{16}$") {
    throw "A Gmail App Password contains 16 letters. Create one at https://myaccount.google.com/apppasswords after enabling 2-Step Verification."
}

$secretsDirectory = Join-Path $env:APPDATA "Microsoft\UserSecrets\$secretsId"
$secretsFile = Join-Path $secretsDirectory "secrets.json"
New-Item -ItemType Directory -Path $secretsDirectory -Force | Out-Null

$settings = [ordered]@{}
if (Test-Path -LiteralPath $secretsFile) {
    $existing = Get-Content -LiteralPath $secretsFile -Raw | ConvertFrom-Json
    foreach ($property in $existing.PSObject.Properties) {
        $settings[$property.Name] = $property.Value
    }
}

$settings["EmailSettings:SmtpHost"] = "smtp.gmail.com"
$settings["EmailSettings:SmtpPort"] = 587
$settings["EmailSettings:UseSsl"] = $true
$settings["EmailSettings:SenderName"] = "Give-AID"
$settings["EmailSettings:SenderEmail"] = $senderEmail
$settings["EmailSettings:Username"] = $senderEmail
$settings["EmailSettings:Password"] = $appPassword
if (-not $settings["EmailSettings:ContactInbox"]) {
    $settings["EmailSettings:ContactInbox"] = $senderEmail
}

$json = $settings | ConvertTo-Json -Depth 5
[System.IO.File]::WriteAllText($secretsFile, $json, (New-Object System.Text.UTF8Encoding($false)))

Write-Host "SMTP configuration saved securely to .NET user-secrets."
Write-Host "Restart GiveAid, then register again to receive the verification email."
