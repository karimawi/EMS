<#
.SYNOPSIS
Sets up EFG Events with Docker Desktop on Windows: asks a few questions, writes .env, then builds and starts everything.

.DESCRIPTION
Run it from a clone of the repository, in PowerShell:

    .\deploy\setup.ps1             asks about the database password, demo data, the port and the event
    .\deploy\setup.ps1 -Defaults   no questions: a new random password, the demo event, http://localhost:8080
    .\deploy\setup.ps1 -NoStart    writes .env only

Run it again whenever you like: it starts from the settings already in .env, and the data stays as it is. If Windows
refuses to run scripts, run this first, in the same window:

    Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
#>
[CmdletBinding()]
param(
    [switch] $Defaults,
    [switch] $NoStart
)

Set-Location (Join-Path $PSScriptRoot '..')
$EnvFile = Join-Path (Get-Location).Path '.env'
$Placeholder = 'Change_me_to_something_long_1'

function Say([string] $Text) { Write-Host ''; Write-Host $Text -ForegroundColor Green }
function Warn([string] $Text) { Write-Host $Text -ForegroundColor Yellow }
function Fail([string] $Text) { Write-Host ''; Write-Host $Text -ForegroundColor Red; exit 1 }

# Runs docker without Windows PowerShell 5.1 turning what it writes to stderr into errors. True when it worked.
function Test-Docker([string[]] $Arguments) {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        & docker @Arguments *> $null
        return $LASTEXITCODE -eq 0
    }
    finally { $ErrorActionPreference = $previous }
}

# --- Reading and writing .env --------------------------------------------------------------------------------------

function Read-EnvLines {
    if (Test-Path $EnvFile) { return @(Get-Content -LiteralPath $EnvFile -Encoding UTF8) }
    return @()
}

# The value of a setting in .env, without the quotes around it.
function Get-Setting([string] $Key) {
    foreach ($line in (Read-EnvLines)) {
        if ($line.StartsWith("$Key=")) {
            $value = $line.Substring($Key.Length + 1)
            if ($value.Length -ge 2 -and ($value[0] -eq "'" -or $value[0] -eq '"') -and $value[-1] -eq $value[0]) {
                $value = $value.Substring(1, $value.Length - 2)
            }
            return $value
        }
    }
    return ''
}

# Sets KEY=value in .env, keeping the comments around it. Values with spaces go in single quotes, which Compose reads
# literally. The file is written UTF-8 without a byte order mark, with Unix line endings, the way Compose likes it.
function Set-Setting([string] $Key, [string] $Value) {
    $Value = $Value.Replace("'", '')
    if ($Value -match '^[A-Za-z0-9_.:/@%^*+~!,-]*$') { $line = "$Key=$Value" } else { $line = "$Key='$Value'" }
    $lines = [System.Collections.Generic.List[string]]::new()
    $found = $false
    foreach ($existing in (Read-EnvLines)) {
        if ($existing.StartsWith("$Key=")) { $lines.Add($line); $found = $true } else { $lines.Add($existing) }
    }
    if (-not $found) { $lines.Add($line) }
    [System.IO.File]::WriteAllText($EnvFile, (($lines -join "`n") + "`n"), (New-Object System.Text.UTF8Encoding $false))
}

# --- Asking --------------------------------------------------------------------------------------------------------

# Enter keeps the default. With -Defaults, nothing is asked.
function Ask([string] $Question, [string] $Default) {
    if ($Defaults) { return $Default }
    $prompt = $Question
    if ($Default) { $prompt = "$Question [$Default]" }
    $answer = Read-Host $prompt
    if ([string]::IsNullOrWhiteSpace($answer)) { return $Default }
    return $answer.Trim()
}

function Ask-YesNo([string] $Question, [bool] $Yes) {
    if ($Defaults) { return $Yes }
    if ($Yes) { $hint = 'Y/n' } else { $hint = 'y/N' }
    $answer = Read-Host "$Question [$hint]"
    if ([string]::IsNullOrWhiteSpace($answer)) { return $Yes }
    return $answer.Trim().ToLowerInvariant().StartsWith('y')
}

function Read-Password([string] $Prompt) {
    # Typed passwords stay hidden; piped ones can't be, and don't need to be.
    if ([Console]::IsInputRedirected) { return Read-Host $Prompt }
    $secure = Read-Host $Prompt -AsSecureString
    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer) }
}

# Why SQL Server, .env or the connection string would refuse a password, or nothing when it's fine.
function Get-PasswordProblem([string] $Password) {
    if ($Password.Length -lt 8) { return 'It needs at least 8 characters.' }
    if ($Password -cnotmatch '^[A-Za-z0-9_.!@%^*+~-]+$') { return 'Use only letters, digits and _ - . ! @ % ^ * + ~' }
    $kinds = 0
    if ($Password -cmatch '[A-Z]') { $kinds++ }
    if ($Password -cmatch '[a-z]') { $kinds++ }
    if ($Password -match '[0-9]') { $kinds++ }
    if ($Password -match '[^A-Za-z0-9]') { $kinds++ }
    if ($kinds -lt 3) { return 'Mix at least three of: upper case, lower case, digits, symbols.' }
    return $null
}

function New-Password {
    $bytes = New-Object byte[] 48
    $random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $random.GetBytes($bytes) } finally { $random.Dispose() }
    $letters = ([Convert]::ToBase64String($bytes) -replace '[^A-Za-z0-9]', '')
    return $letters.Substring(0, 28) + 'Aa1'
}

function Test-Port([string] $Port) {
    $number = 0
    return [int]::TryParse($Port, [ref] $number) -and $number -ge 1 -and $number -le 65535
}

# --- Checks ----------------------------------------------------------------------------------------------------------

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    Fail 'Docker is not installed. Install Docker Desktop (https://www.docker.com/products/docker-desktop/), start it, then run this again.'
}
if (-not (Test-Docker @('compose', 'version'))) { Fail "Docker Compose v2 isn't available ('docker compose'). Update Docker Desktop, then run this again." }
if (-not (Test-Docker @('info'))) { Fail "Docker isn't running. Start Docker Desktop, wait for it to say it's running, then run this again." }

# The database volume outlives .env: if it's there, SQL Server already has a password.
$previous = $ErrorActionPreference
$ErrorActionPreference = 'Continue'
$volumes = & docker volume ls -q --filter 'label=com.docker.compose.project=efg-events' --filter 'label=com.docker.compose.volume=db-data' 2>$null
$ErrorActionPreference = $previous
$DatabaseExists = [bool] $volumes

Write-Host 'EFG Events setup' -ForegroundColor White
if (Test-Path $EnvFile) {
    Write-Host 'Found .env from an earlier setup: Enter keeps each of its settings.'
}
else {
    Copy-Item -LiteralPath (Join-Path (Get-Location).Path '.env.example') -Destination $EnvFile -ErrorAction Stop
    Write-Host 'Press Enter to take the suggestion in [brackets].'
}

# --- The questions -----------------------------------------------------------------------------------------------------

Say 'Database'
$current = Get-Setting 'EMS_DB_PASSWORD'
if ($current -eq $Placeholder) { $current = '' }
if ($DatabaseExists -and $current) {
    Write-Host 'The database already exists, so it keeps its password (SQL Server would refuse a new one).'
    $password = $current
}
elseif ($DatabaseExists) {
    if ($Defaults) { Fail 'The database already exists, but .env has no password for it. Run this without -Defaults to enter it.' }
    Warn 'The database already exists, but .env has no password for it. Enter the one it was created with.'
    $password = Read-Password 'Database password'
}
else {
    while ($true) {
        if ($current) { $hint = 'Enter to keep the one in .env' } else { $hint = 'Enter to make up a strong one' }
        if ($Defaults) { $password = '' } else { $password = Read-Password "Database password ($hint)" }
        if (-not $password -and $current) { $password = $current; break }
        if (-not $password) { $password = New-Password; Write-Host "Made up a 31-character password; it's in .env."; break }
        $problem = Get-PasswordProblem $password
        if (-not $problem) { break }
        Warn $problem
    }
}
Set-Setting 'EMS_DB_PASSWORD' $password

if ($DatabaseExists) { Write-Host 'The database has its data already, so the demo setting only matters if it is ever empty again.' }
$demo = Ask-YesNo 'Start with the demo event (hotels, investors, presenters and meetings to try things with)?' ((Get-Setting 'EMS_SAMPLE_DATA') -ne 'false')
if ($demo) { Set-Setting 'EMS_SAMPLE_DATA' 'true' } else { Set-Setting 'EMS_SAMPLE_DATA' 'false' }

Say 'Address'
# On your own machine it's plain HTTP on a port of its own; a domain with HTTPS is for servers (deploy/install.sh).
Set-Setting 'EMS_SITE_ADDRESS' ':80'
while ($true) {
    $httpPort = Ask 'Port to open it on' ((Get-Setting 'EMS_HTTP_PORT'), '8080' | Where-Object { $_ } | Select-Object -First 1)
    if (Test-Port $httpPort) { break }
    Warn "That isn't a port number (1-65535)."
}
Set-Setting 'EMS_HTTP_PORT' $httpPort
$httpsPort = (Get-Setting 'EMS_HTTPS_PORT'), '8443' | Where-Object { $_ } | Select-Object -First 1
Set-Setting 'EMS_HTTPS_PORT' $httpsPort

Say 'The event'
$name = Ask 'Event name, for invites and confirmations' ((Get-Setting 'EMS_EVENT_NAME'), 'EFG Holding investor meetings' | Where-Object { $_ } | Select-Object -First 1)
Set-Setting 'EMS_EVENT_NAME' ($name -replace '["$`\\]', '')

while ($true) {
    $date = Ask 'First day of the event, YYYY-MM-DD (Enter for today)' (Get-Setting 'EMS_EVENT_DATE')
    $parsed = [datetime]::MinValue
    if (-not $date -or [datetime]::TryParseExact($date, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::None, [ref] $parsed)) { break }
    Warn 'Write the date like 2026-11-19.'
}
Set-Setting 'EMS_EVENT_DATE' $date

while ($true) {
    $zone = Ask 'Time zone of the meetings, like Africa/Cairo or Europe/London' ((Get-Setting 'EMS_TIME_ZONE'), 'Africa/Cairo' | Where-Object { $_ } | Select-Object -First 1)
    if ($zone -match '^(UTC|[A-Za-z_]+(/[A-Za-z0-9_+-]+)+)$') { break }
    Warn "That doesn't look like a time zone name. Use one like Africa/Cairo or Europe/London."
}
Set-Setting 'EMS_TIME_ZONE' $zone

while ($true) {
    $code = (Ask 'Calling code of the country most numbers are from, without +' ((Get-Setting 'EMS_COUNTRY_CODE'), '20' | Where-Object { $_ } | Select-Object -First 1)).TrimStart('+')
    if ($code -match '^[0-9]{1,3}$') { break }
    Warn 'A calling code is 1 to 3 digits, like 20 for Egypt or 44 for the UK.'
}
Set-Setting 'EMS_COUNTRY_CODE' $code

if (Ask-YesNo 'Set the optional extras (SSIS folders, a logo.dev key, SSRS)?' $false) {
    Say 'Optional'
    $folders = [ordered] @{
        'EMS_SSIS_INBOX'             = 'Folder for hotel CSV files waiting for SSIS, like C:\EMS\Import\Hotels'
        'EMS_SSIS_PARTICIPANT_INBOX' = 'Folder for investor and presenter CSV files waiting for SSIS'
    }
    foreach ($key in $folders.Keys) {
        while ($true) {
            $folder = Ask "$($folders[$key]) (Enter for a Docker volume)" (Get-Setting $key)
            if (-not $folder) { break }
            try {
                New-Item -ItemType Directory -Force -Path $folder -ErrorAction Stop | Out-Null
                # Docker Desktop takes C:/EMS/... as well as C:\EMS\..., and forward slashes need no quoting in .env.
                $folder = $folder.Replace('\', '/')
                break
            }
            catch { Warn "Couldn't create that folder: $($_.Exception.Message)" }
        }
        Set-Setting $key $folder
    }
    while ($true) {
        $token = Ask 'logo.dev publishable key, pk_... (Enter for none)' (Get-Setting 'EMS_LOGO_DEV_TOKEN')
        if (-not $token -or $token -match '^pk_[A-Za-z0-9_-]+$') { break }
        Warn 'A publishable key starts with pk_.'
    }
    Set-Setting 'EMS_LOGO_DEV_TOKEN' $token
    Set-Setting 'EMS_REPORT_SERVER_URL' (Ask 'SSRS web service, like http://reports.example.com/ReportServer (Enter for none)' (Get-Setting 'EMS_REPORT_SERVER_URL'))
}

# --- Starting ----------------------------------------------------------------------------------------------------------

if ($httpPort -eq '80') { $address = 'http://localhost' } else { $address = "http://localhost:$httpPort" }

Say 'Saved the settings in .env'
if ($NoStart) { exit 0 }
if (-not (Ask-YesNo 'Build and start EFG Events now?' $true)) {
    Write-Host 'Start it later with: docker compose up -d --build'
    exit 0
}

Say 'Starting EFG Events. The first run downloads SQL Server and builds the app, which takes a few minutes...'
& docker compose up --detach --build --wait --wait-timeout 900
if ($LASTEXITCODE -ne 0) { Fail "Docker couldn't start everything. See what went wrong with: docker compose logs" }

Say "EFG Events is running at $address"
Write-Host @'
Handy commands, from this folder:
  docker compose exec web ems-demo status   what's in the database, and the saved demo
  docker compose exec web ems-demo clear    put the demo aside and start the real event empty
  docker compose exec web ems-demo load     bring the demo back into an empty database
  docker compose exec web ems-demo save     make what's in the database now the demo
  docker compose logs -f web                follow the app's log
'@
