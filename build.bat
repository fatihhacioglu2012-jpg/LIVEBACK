@echo off
rem LIVEBACK - Windows derleme betigi (.NET 8 SDK gerekir)
dotnet publish "%~dp0src\Liveback" -c Release -r win-x64 --self-contained true -o "%~dp0dist\Liveback" %*
if errorlevel 1 (echo Derleme basarisiz. & exit /b 1)
echo Cikti: %~dp0dist\Liveback\Liveback.exe
