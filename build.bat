@echo off
REM ================================================================
REM  QuickCMD Hub - Script de compilation
REM  Compile le code source C# en executable console (.exe)
REM  Utilise le compilateur csc.exe fourni avec .NET Framework
REM ================================================================

title Compilation QuickCMD Hub

echo.
echo =============================================
echo    Compilation de QuickCMD Hub
echo =============================================
echo.

REM Chemin du compilateur C# (.NET Framework 4.x)
set csc="C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"

REM Verification de la presence du compilateur
if not exist %csc% (
    echo [ERREUR] Compilateur C# introuvable !
    echo.
    echo Assurez-vous que .NET Framework est installe :
    echo https://dotnet.microsoft.com/download/dotnet-framework
    echo.
    pause
    exit /b 1
)

REM Nettoyage de l'executable precedent (s'il existe)
if exist QuickCMD.exe (
    del /f /q QuickCMD.exe >nul 2>&1
)

echo [*] Compilation en cours...

REM Compilation en application CONSOLE (/target:exe) :
REM   Le hub gere lui-meme son interface dans le terminal
REM   /win32manifest:app.manifest demande les droits administrateur
REM   /win32icon:icon.ico ajoute une icone a l'executable
REM   /reference:System.Drawing.dll pour l'affichage d'images
%csc% /target:exe /reference:System.Drawing.dll /win32manifest:app.manifest /win32icon:icon.ico /out:QuickCMD.exe Program.cs

REM Verification du code de retour du compilateur
if errorlevel 1 (
    echo.
    echo [ERREUR] La compilation a echoue.
    echo.
    pause
    exit /b 1
)

echo [SUCCES] QuickCMD.exe a ete cree avec succes !
echo.

echo =============================================
echo  Utilisation :
echo    QuickCMD.exe                    - Lancer le Hub
echo    QuickCMD.exe /cmd               - Terminal classique
    echo    QuickCMD.exe /theme:[0-6]       - Theme au demarrage (0=Cyberpunk..6=Hacker)
echo    QuickCMD.exe /admin             - (via Hub /admin)
echo =============================================
echo.

echo Appuyez sur une touche pour lancer le Hub...
pause >nul

REM Lancer le programme compile
start "" QuickCMD.exe
