@echo off
rem Lanzador de la version de desarrollo para Windows.
setlocal
cd /d "%~dp0"
dotnet run -c Release --project "BuscadorLibrosSrMomo5000\BuscadorLibrosSrMomo5000.csproj" -- %*
