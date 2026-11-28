@echo off
title KnfxHub
cd /d "%~dp0"
set LOG=%~dp0lancement.log

echo KnfxHub - lancement du %date% %time% > "%LOG%"
echo Dossier : %cd% >> "%LOG%"

if not exist "KnfxHub.slnx" (
  echo.
  echo  [ERREUR] Ce fichier doit etre DANS le dossier KnfxHub,
  echo  juste a cote du fichier KnfxHub.slnx.
  echo  Dossier actuel : %cd%
  echo PAS DE KnfxHub.slnx >> "%LOG%"
  goto fin
)

where dotnet >> "%LOG%" 2>&1
if errorlevel 1 goto nodotnet
dotnet --list-sdks >> "%LOG%" 2>&1
dotnet --list-sdks | findstr /b "10." >nul
if errorlevel 1 goto nodotnet

rem Knfx-Hub encore ouvert (meme cache avec Ctrl+P) bloque la construction.
:attente
tasklist /fi "imagename eq KnfxHub.exe" 2>nul | find /i "KnfxHub.exe" >nul
if not errorlevel 1 (
  echo.
  echo  Knfx-Hub est encore ouvert : la mise a jour ne peut pas le remplacer.
  echo  Ferme-le avec la croix X en haut a droite de sa fenetre
  echo  ^(s'il est cache, Ctrl+P le fait reapparaitre^),
  echo  puis appuie sur une touche ici.
  pause >nul
  goto attente
)

echo.
echo  [1/2] Construction de KnfxHub (2 a 5 minutes la premiere fois)...
echo.
dotnet build src\KnfxHub.App -c Release -nologo -v q -o "%~dp0programme" > build.log 2>&1
set BUILDCODE=%errorlevel%
type build.log >> "%LOG%"
if not "%BUILDCODE%"=="0" (
  echo  [ERREUR] La construction a echoue. Les erreurs :
  echo.
  findstr /i /c:"error" build.log
  echo.
  echo  Envoie le fichier lancement.log ^(dans ce dossier^) a Claude.
  goto fin
)
echo  Construction reussie.

set EXE=%~dp0programme\KnfxHub.exe
if not exist "%EXE%" (
  echo  [ERREUR] KnfxHub.exe introuvable dans le dossier "programme".
  dir /b "%~dp0programme" >> "%LOG%" 2>&1
  echo  Envoie le fichier lancement.log a Claude.
  goto fin
)

rem Le raccourci "Knfx-Hub" du bureau est refait a chaque fois pour viser
rem ce KnfxHub.exe-ci : un ancien raccourci pouvait lancer une vieille copie.
powershell -NoProfile -ExecutionPolicy Bypass -Command "$d=[Environment]::GetFolderPath('Desktop'); $l=(New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path $d 'Knfx-Hub.lnk')); $l.TargetPath='%EXE%'; $l.WorkingDirectory='%~dp0programme'; $l.IconLocation='%~dp0assets\app.ico'; $l.Save()" >> "%LOG%" 2>&1
echo  Raccourci du bureau "Knfx-Hub" mis a jour.

echo.
echo  [2/2] Ouverture de KnfxHub : %EXE%
echo  Lancement de %EXE% >> "%LOG%"
start "" "%EXE%"
echo.
echo  La fenetre de KnfxHub doit apparaitre dans quelques secondes.
echo  Si rien n'apparait, envoie a Claude :
echo   - le fichier lancement.log de ce dossier
echo   - le dernier fichier du dossier %%LOCALAPPDATA%%\KnfxHub\logs
goto fin

:nodotnet
echo.
echo  [ERREUR] Il manque le SDK .NET 10 (gratuit, de Microsoft).
echo.
echo  1. La page de telechargement va s'ouvrir.
echo  2. Dans la colonne "SDK", clique sur "x64" pour Windows.
echo  3. Installe-le, puis double-clique a nouveau sur ce fichier.
echo PAS DE SDK 10 >> "%LOG%"
start https://dotnet.microsoft.com/download/dotnet/10.0

:fin
echo.
echo  Appuie sur une touche pour fermer cette fenetre.
pause >nul
