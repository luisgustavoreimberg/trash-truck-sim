@echo off
rem Builds and opens the game. Extra arguments go to Godot.
rem Set GODOT to use a Godot console executable from another folder.
setlocal
if not defined GODOT set "GODOT=D:\Tools\Godot\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64_console.exe"
if not exist "%GODOT%" (
    echo Godot nao encontrado em "%GODOT%". Defina a variavel GODOT.
    pause
    exit /b 1
)

call "%~dp0build.bat" || exit /b 1
"%GODOT%" --path "%~dp0..\src\Game" %*
