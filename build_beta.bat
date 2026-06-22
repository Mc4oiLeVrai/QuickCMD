@echo off
chcp 65001 >nul
title QuickCMD - BUILD BETA

set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
set SRC=%~dp0Program.cs
set OUT=%~dp0QuickCMD_Beta.exe

echo ===== QuickCMD - Compilation BETA =====
echo.

if not exist "%CSC%" (
    echo [ERREUR] csc.exe introuvable
    pause
    exit /b 1
)

"%CSC%" /nologo /target:winexe /out:"%OUT%" /reference:System.Net.Http.dll /reference:System.Data.dll /win32manifest:"%~dp0app.manifest" /win32icon:"%~dp0icon.ico" "%SRC%"

if %ERRORLEVEL%==0 (
    echo.
    echo [OK] Compilation reussie !
    for %%I in ("%OUT%") do echo      Taille: %%~zI octets
) else (
    echo.
    echo [ERREUR] Echec compilation
)

echo.
pause
