@echo off
setlocal
set "SMZ_CONTA_APPDATA=%~dp0Dati"
if not exist "%SMZ_CONTA_APPDATA%\smz-conta.db" (
    echo Database reale locale non trovato. Avvio annullato.
    pause
    exit /b 1
)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Avvia-SMZ.ps1"
if errorlevel 1 (
    echo Avvio di SMZ non riuscito.
    pause
    exit /b 1
)
exit /b 0
