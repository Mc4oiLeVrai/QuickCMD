@echo off
chcp 65001 >nul
title QuickCMD - BUILD SELECTION
echo =============================================
echo    QuickCMD - Selection de build
echo =============================================
echo.
echo  [1] STABLE - Fonctionnalites de base, moins de bugs
echo  [2] BETA   - Toutes les fonctions, peut contenir des bugs
echo.
set /p c="Choix (1/2) : "
if "%c%"=="1" (
    call "%~dp0build_stable.bat"
) else if "%c%"=="2" (
    call "%~dp0build_beta.bat"
) else (
    echo Choix invalide.
    pause
    exit /b 1
)
