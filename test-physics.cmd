@echo off
rem Builds the game and runs every physics scenario without opening a window. Exits with 1 when anything fails.
rem Set GODOT to use a Godot console executable from another folder.
setlocal
if not defined GODOT set "GODOT=D:\Tools\Godot\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64_console.exe"
set "GAME=%~dp0src\Game"
set "LOG=%~dp0src\Game\.godot\physics-scenarios.log"

dotnet build "%GAME%" -v quiet -nologo || exit /b 1
if not exist "%GODOT%" (
    echo Godot nao encontrado em "%GODOT%". Defina a variavel GODOT.
    exit /b 1
)

rem An old log must never be taken for the result of this run.
del /f /q "%LOG%" >nul 2>&1
if exist "%LOG%" (
    echo Nao foi possivel apagar o log anterior: "%LOG%"
    exit /b 1
)

rem A fresh clone has no imported resources yet.
if not exist "%GAME%\.godot\imported" "%GODOT%" --headless --path "%GAME%" --import >nul 2>&1

rem Scenarios that fail to load never quit by themselves, and --quit-after then exits with 0. Only the verdict counts.
"%GODOT%" --headless --path "%GAME%" --fixed-fps 60 --quit-after 12000 res://Scenarios/PhysicsScenarios.tscn > "%LOG%" 2>&1
rem The log is UTF-8, so the accents need that code page while it is shown.
for /f "tokens=2 delims=:" %%c in ('chcp') do set "CODEPAGE=%%c"
chcp 65001 >nul
type "%LOG%"
findstr /b /c:"APROVADO" "%LOG%" >nul
set "FAILED=%ERRORLEVEL%"
if not "%FAILED%"=="0" (
    echo.
    echo FALHAS:
    findstr /b /c:"[FALHOU]" "%LOG%"
)
chcp %CODEPAGE% >nul
if "%FAILED%"=="0" exit /b 0
echo A fisica nao foi aprovada. Log completo: "%LOG%"
exit /b 1
