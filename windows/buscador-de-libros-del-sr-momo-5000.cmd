@echo off
rem Lanzador Windows para Buscador de Libros del Sr. Momo 5000 (delega en el .ps1 de esta carpeta)
setlocal
powershell -ExecutionPolicy Bypass -File "%~dp0buscador-de-libros-del-sr-momo-5000.ps1" %*
exit /b %ERRORLEVEL%
