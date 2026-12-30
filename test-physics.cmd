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

rem A fresh clone has no imported resources yet.
if not exist "%GAME%\.godot\imported" "%GODOT%" --headless --path "%GAME%" --import >nul 2>&1

rem Scenarios that fail to load never quit by themselves, and --quit-after then exits with 0. Only the verdict counts.
"%GODOT%" --headless --path "%GAME%" --fixed-fps 60 --quit-after 12000 res://Scenarios/PhysicsScenarios.tscn > "%LOG%" 2>&1
type "%LOG%"
findstr /b /c:"APROVADO" "%LOG%" >nul && exit /b 0
echo.
echo FALHAS:
findstr /b /c:"[FALHOU]" "%LOG%"
echo A fisica nao foi aprovada. Log completo: "%LOG%"
exit /b 1
