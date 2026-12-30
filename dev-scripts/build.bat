@echo off
rem Builds the whole solution. Exits with 1 when it fails.
dotnet build "%~dp0..\TrashTruckSimulator.sln" -nologo
if not errorlevel 1 exit /b 0
echo.
echo O build falhou.
rem Keeps the window open when started with a double click.
pause
exit /b 1
