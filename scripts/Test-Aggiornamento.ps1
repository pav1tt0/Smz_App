param(
    [Parameter(Mandatory = $true)][string]$Executable,
    [Parameter(Mandatory = $true)][string]$OperationalVerificationFile
)
$ErrorActionPreference = 'Stop'
$repoRoot = [IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot))
$testRoot = [IO.Path]::GetFullPath((Join-Path $repoRoot '.codex-build')) + '\'
$verification = Get-Content -LiteralPath $OperationalVerificationFile -Raw | ConvertFrom-Json
$installed = [IO.Path]::GetFullPath($verification.InstalledDirectory)
if (-not $installed.StartsWith($testRoot, [StringComparison]::OrdinalIgnoreCase)) { throw 'Si possono aggiornare soltanto installazioni fittizie sotto .codex-build.' }
$settingsPath = Join-Path $installed 'installazione.json'
$settings = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
$database = [IO.Path]::GetFullPath($settings.DatabasePath)
if (-not $database.StartsWith($testRoot, [StringComparison]::OrdinalIgnoreCase)) { throw 'Database non isolato dal profilo operativo.' }
$root = Join-Path $testRoot ('collaudo-aggiornamento-completo-' + [Guid]::NewGuid().ToString('N'))
$payloadDirectory = Join-Path $root 'Contenuto verificato'
New-Item -ItemType Directory -Path $root -Force | Out-Null
$processInfo = New-Object Diagnostics.ProcessStartInfo
$processInfo.FileName = [IO.Path]::GetFullPath($Executable)
$processInfo.UseShellExecute = $false
$processInfo.CreateNoWindow = $true
$processInfo.Arguments = '--verify-payload "' + $payloadDirectory + '"'
$process = [Diagnostics.Process]::Start($processInfo)
try { $process.WaitForExit(); if ($process.ExitCode -ne 0) { throw 'Contenuto incorporato non verificato.' } } finally { $process.Dispose() }
$manifestPath = Join-Path $payloadDirectory 'manifest.json'
Copy-Item -LiteralPath (Join-Path $payloadDirectory 'verifica.json') -Destination $manifestPath
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$payload = Join-Path $root 'payload.zip'
$payloadFiles = @($manifest.Files | ForEach-Object { Join-Path $payloadDirectory $_.Path }) + @($manifestPath)
Compress-Archive -LiteralPath $payloadFiles -DestinationPath $payload
$probe = Join-Path $PSScriptRoot 'SMZ.DeploymentCheck\bin\Release\net8.0-windows\SMZ.DeploymentCheck.dll'
function Fingerprint([string]$Path) {
    $value = & dotnet $probe fingerprint $Path
    if ($LASTEXITCODE -ne 0) { throw 'Impronta dati non leggibile.' }
    return $value
}
function Assert([bool]$Condition, [string]$Message) { if (-not $Condition) { throw $Message } }
$fingerprint = Fingerprint $database
$databaseHash = (Get-FileHash -LiteralPath $database -Algorithm SHA256).Hash
$settingsHash = (Get-FileHash -LiteralPath $settingsPath -Algorithm SHA256).Hash
$oldProgramHash = (Get-FileHash -LiteralPath (Join-Path $installed 'SMZ.App.exe') -Algorithm SHA256).Hash
$dataRoot = [IO.Path]::GetDirectoryName($database)
$displayPath = Join-Path $dataRoot 'display-settings.json'
$backupSettingsPath = Join-Path $dataRoot 'backup-settings.json'
'{"ZoomPercent":120}' | Set-Content -LiteralPath $displayPath -Encoding UTF8
'{"ExternalBackupDirectory":"Z:\\Backup-fittizio"}' | Set-Content -LiteralPath $backupSettingsPath -Encoding UTF8
$displayHash = (Get-FileHash -LiteralPath $displayPath -Algorithm SHA256).Hash
$backupSettingsHash = (Get-FileHash -LiteralPath $backupSettingsPath -Algorithm SHA256).Hash
New-Item -ItemType Directory -Path (Join-Path $dataRoot 'Export') -Force | Out-Null
[IO.File]::WriteAllText((Join-Path $dataRoot 'Export\documento-collaudo.txt'), 'Export da preservare')
$shortcuts = @(Get-ChildItem -LiteralPath $verification.TestRoot -Filter '*.lnk' -Recurse -File | ForEach-Object {
    @{ Path = $_.FullName; SHA256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash }
})
$runner = Join-Path $PSScriptRoot 'SMZ.Updater.Tests\bin\Release\net8.0-windows\SMZ.Updater.Tests.dll'
$reportPath = Join-Path $root 'esito-engine.json'
& dotnet $runner --apply-fixture $installed $payload $reportPath
if ($LASTEXITCODE -ne 0) { throw 'Aggiornamento della fixture non riuscito.' }
$result = Get-Content -LiteralPath $reportPath -Raw | ConvertFrom-Json
Assert ((Fingerprint $database) -eq $fingerprint) 'Dati, account o cataloghi modificati.'
Assert ((Get-FileHash -LiteralPath $database -Algorithm SHA256).Hash -eq $databaseHash) 'Database modificato fisicamente dall''updater.'
Assert ((Get-FileHash -LiteralPath $settingsPath -Algorithm SHA256).Hash -eq $settingsHash) 'Configurazione installazione modificata.'
Assert ((Get-FileHash -LiteralPath $displayPath -Algorithm SHA256).Hash -eq $displayHash) 'Preferenze grafiche modificate.'
Assert ((Get-FileHash -LiteralPath $backupSettingsPath -Algorithm SHA256).Hash -eq $backupSettingsHash) 'Impostazioni backup modificate.'
foreach ($shortcut in $shortcuts) {
    Assert ((Get-FileHash -LiteralPath $shortcut.Path -Algorithm SHA256).Hash -eq $shortcut.SHA256) 'Collegamento modificato.'
}
Assert ((Get-FileHash -LiteralPath (Join-Path $result.PreviousProgramDirectory 'SMZ.App.exe') -Algorithm SHA256).Hash -eq $oldProgramHash) 'Programma precedente non conservato.'
foreach ($file in $manifest.Files) {
    Assert ((Get-FileHash -LiteralPath (Join-Path $installed $file.Path) -Algorithm SHA256).Hash -eq $file.SHA256) 'File installato non corrispondente al contenuto dell''EXE.'
}
Assert (-not (Test-Path -LiteralPath (Join-Path $installed '.smz-aggiornamento-in-corso'))) 'Marcatore aggiornamento non rimosso.'
$restoreDirectory = Join-Path $root 'Ripristino del backup updater'
$restoreReport = Join-Path $root 'esito-ripristino.json'
$restore = New-Object Diagnostics.ProcessStartInfo
$restore.FileName = Join-Path $installed 'SMZ.App.exe'
$restore.UseShellExecute = $false
$restore.CreateNoWindow = $true
$restore.Arguments = '--prepare-operational-database "' + $result.SafetyBackupPath + '" "' + $restoreDirectory + '" "' + $restoreReport + '"'
$process = [Diagnostics.Process]::Start($restore)
try { $process.WaitForExit(); if ($process.ExitCode -ne 0) { throw 'Il programma operativo non riesce a leggere il backup creato dall''updater.' } } finally { $process.Dispose() }
$restored = Get-Content -LiteralPath $restoreReport -Raw | ConvertFrom-Json
Assert ($restored.Success -and $restored.HasUsers) 'Ripristino senza account.'
Assert ((Fingerprint $restored.DatabasePath) -eq $fingerprint) 'Il backup dell''updater non recupera tutti i dati.'
Assert ((Get-Content -LiteralPath (Join-Path $restoreDirectory 'Export\documento-collaudo.txt') -Raw) -eq 'Export da preservare') 'Export non ripristinato.'
@{
    Executable = [IO.Path]::GetFullPath($Executable); SHA256 = (Get-FileHash -LiteralPath $Executable -Algorithm SHA256).Hash
    EngineReport = $reportPath; Backup = $result.SafetyBackupPath; RestoredData = $restored.DatabasePath
    Checks = @('EXE autonomo e contenuto verificato', 'File installati corrispondenti all''EXE', 'Dati account e cataloghi invariati',
        'DB invariato byte per byte', 'installazione.json invariato', 'Preferenze grafiche conservate', 'Impostazioni backup conservate',
        'Collegamenti conservati', 'Programma precedente conservato', 'Fine aggiornamento senza marcatore',
        'Backup updater letto dal programma operativo', 'Ripristino completo di dati e account', 'Export ripristinato')
} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $root 'esito-collaudo.json') -Encoding UTF8
Write-Host "OK: 13 verifiche di integrazione. Risultati: $root"
