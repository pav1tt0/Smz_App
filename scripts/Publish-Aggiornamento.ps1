param(
    [ValidatePattern('^[A-Za-z0-9][A-Za-z0-9._-]+$')]
    [string]$PackageName = ('SMZ-Aggiornamento-win-x64-' + (Get-Date -Format 'yyyy-MM-dd')),
    [string]$OperationalPackageDirectory
)
$ErrorActionPreference = 'Stop'
$repoRoot = [IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot))
$dist = Join-Path $repoRoot 'dist'
$destination = Join-Path $dist ($PackageName + '.exe')
if (Test-Path -LiteralPath $destination) { throw 'Eseguibile gia esistente: scegliere un altro nome.' }
if ([string]::IsNullOrWhiteSpace($OperationalPackageDirectory)) {
    $operationalName = $PackageName + '-Base'
    & (Join-Path $PSScriptRoot 'Publish-Operativo.ps1') -PackageName $operationalName
    $OperationalPackageDirectory = Join-Path $dist $operationalName
}
$OperationalPackageDirectory = [IO.Path]::GetFullPath($OperationalPackageDirectory)
$manifest = Get-Content -LiteralPath (Join-Path $OperationalPackageDirectory 'manifest.json') -Raw | ConvertFrom-Json
if ($manifest.PackageKind -ne 'Operational' -or $manifest.Configuration -ne 'Release' -or $manifest.DatabaseIncluded -ne $false -or $manifest.RequiresSelectedDatabase -ne $true) {
    throw 'Usare una distribuzione operativa Release senza dati di esempio.'
}
$stage = Join-Path $repoRoot ('.codex-build\aggiornamento-' + [Guid]::NewGuid().ToString('N'))
$payloadDirectory = Join-Path $stage 'Payload'
New-Item -ItemType Directory -Path $payloadDirectory -Force | Out-Null
$names = @('SMZ.App.exe', 'Avvia-SMZ.ps1', 'AVVIA-SMZ.cmd', 'LEGGIMI-PRIMA.txt', 'MANUALE_UTENTE_SMZ.md')
$files = @()
foreach ($name in $names) {
    $relative = if ($name -in @('SMZ.App.exe', 'Avvia-SMZ.ps1', 'AVVIA-SMZ.cmd')) { 'App\' + $name } else { $name }
    $entries = @($manifest.Files | Where-Object { $_.Path -eq $relative })
    if ($entries.Count -ne 1) { throw "File non verificato nel pacchetto operativo: $name" }
    $source = Join-Path $OperationalPackageDirectory $relative
    $hash = (Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
    if ($hash -ne $entries[0].SHA256) { throw "File operativo alterato: $name" }
    Copy-Item -LiteralPath $source -Destination (Join-Path $payloadDirectory $name)
    $files += @{ Path = $name; SHA256 = $hash }
}
@{
    Package = $PackageName; PackageKind = 'ProgramUpdate'; Configuration = 'Release'; Runtime = 'win-x64'
    DatabaseIncluded = $false; RequiresSelectedDatabase = $true; Files = $files
} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $payloadDirectory 'manifest.json') -Encoding UTF8
$payload = Join-Path $stage 'SMZ.UpdatePayload.zip'
Compress-Archive -Path (Join-Path $payloadDirectory '*') -DestinationPath $payload -CompressionLevel Optimal
$output = Join-Path $stage 'Eseguibile'
& dotnet publish (Join-Path $PSScriptRoot 'SMZ.Updater\SMZ.Updater.csproj') -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false `
    "-p:UpdatePayloadPath=$payload" -o $output --ignore-failed-sources
if ($LASTEXITCODE -ne 0) { throw 'Compilazione aggiornamento non riuscita.' }
$exe = Join-Path $output 'Aggiorna-SMZ.exe'
$verification = Join-Path $stage 'Verifica-eseguibile'
$start = New-Object Diagnostics.ProcessStartInfo
$start.FileName = $exe
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.Arguments = '--verify-payload "' + $verification + '"'
$process = [Diagnostics.Process]::Start($start)
try { $process.WaitForExit(); if ($process.ExitCode -ne 0) { throw 'Verifica del contenuto incorporato non riuscita.' } } finally { $process.Dispose() }
New-Item -ItemType Directory -Path $dist -Force | Out-Null
Copy-Item -LiteralPath $exe -Destination $destination
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'updater-package\LEGGIMI-AGGIORNAMENTO.txt') -Destination ($destination + '.LEGGIMI.txt')
$hash = (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash
"$hash  $([IO.Path]::GetFileName($destination))" | Set-Content -LiteralPath ($destination + '.sha256.txt') -Encoding ASCII
@{
    Executable = $destination; SHA256 = $hash; PackageKind = 'ProgramUpdate'; Runtime = 'win-x64'
    Configuration = 'Release'; SelfContained = $true; DatabaseIncluded = $false
    OperationalPackage = $OperationalPackageDirectory; PayloadVerification = $verification
} | ConvertTo-Json | Set-Content -LiteralPath ($destination + '.json') -Encoding UTF8
Write-Host "Aggiornamento pronto: $destination"
Write-Host "SHA256: $hash"
