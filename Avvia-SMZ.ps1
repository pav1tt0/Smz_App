param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",
    [switch]$NoBuild
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectPath = Join-Path $repoRoot "SMZ.Conta.App\SMZ.Conta.App.csproj"
$dataDirectory = Join-Path $repoRoot "Dati"

if (-not (Test-Path -LiteralPath (Join-Path $dataDirectory "smz-conta.db") -PathType Leaf)) {
    throw "Database reale locale non trovato in $dataDirectory. Avvio annullato."
}

$env:SMZ_CONTA_APPDATA = $dataDirectory

if (-not (Test-Path -LiteralPath $projectPath)) {
    throw "Progetto non trovato: $projectPath"
}

$arguments = @(
    "run",
    "--project", $projectPath,
    "-c", $Configuration
)

if ($NoBuild) {
    $arguments += "--no-build"
}

& dotnet @arguments

if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
