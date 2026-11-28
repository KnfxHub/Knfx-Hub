@echo off
title KnfxHub - version a partager
cd /d "%~dp0"
set LOG=%~dp0partage.log
echo KnfxHub - version a partager du %date% %time% > "%LOG%"

if not exist "KnfxHub.slnx" (
  echo  [ERREUR] Ce fichier doit etre DANS le dossier KnfxHub, a cote de KnfxHub.slnx.
  goto fin
)

where dotnet >> "%LOG%" 2>&1
if errorlevel 1 goto nodotnet
dotnet --list-sdks | findstr /b "10." >nul
if errorlevel 1 goto nodotnet

set OUT=%~dp0partage\KnfxHub
set ZIP=%~dp0KnfxHub-a-partager.zip

echo.
echo  [1/2] Preparation d'une version autonome (quelques minutes)...
echo        Ton ami n'aura rien a installer, meme pas .NET.
echo.
if exist "%~dp0partage" rmdir /s /q "%~dp0partage"
if exist "%ZIP%" del /q "%ZIP%"

dotnet publish src\KnfxHub.App -c Release -r win-x64 --self-contained true -nologo -v q -o "%OUT%" >> "%LOG%" 2>&1
if errorlevel 1 (
  echo  [ERREUR] La preparation a echoue. Envoie le fichier partage.log a Claude.
  goto fin
)
if not exist "%OUT%\KnfxHub.exe" (
  echo  [ERREUR] KnfxHub.exe absent. Envoie le fichier partage.log a Claude.
  goto fin
)

copy /y "%~dp0LICENSE" "%OUT%\LICENSE.txt" >nul
copy /y "%~dp0THIRD-PARTY-NOTICES.md" "%OUT%\THIRD-PARTY-NOTICES.md" >nul
(
  echo KnfxHub
  echo =======
  echo.
  echo 1. Decompresse ce dossier ou tu veux ^(par exemple dans Documents^).
  echo 2. Double-clique sur KnfxHub.exe. Rien d'autre a installer.
  echo    Au premier lancement, KnfxHub telecharge lui-meme ADB et scrcpy.
  echo 3. Si Windows affiche "Windows a protege votre ordinateur" :
  echo    clique sur "Informations complementaires" puis "Executer quand meme".
  echo 4. Pour un raccourci : clic droit sur KnfxHub.exe ^> Envoyer vers ^> Bureau.
  echo.
  echo Sur chaque tablette ou telephone : activer les Options pour les
  echo developpeurs, puis le Debogage USB, et accepter l'autorisation
  echo quand le PC la demande.
) > "%OUT%\LISEZ-MOI.txt"

echo  [2/2] Creation du fichier zip...
powershell -NoProfile -Command "Compress-Archive -Path '%OUT%' -DestinationPath '%ZIP%' -Force" >> "%LOG%" 2>&1
if not exist "%ZIP%" (
  echo  [ERREUR] Le zip n'a pas pu etre cree. Envoie le fichier partage.log a Claude.
  goto fin
)

echo.
echo  C'est pret : KnfxHub-a-partager.zip, dans ce dossier.
echo  Envoie ce fichier a ton ami.
explorer /select,"%ZIP%"
goto fin

:nodotnet
echo.
echo  [ERREUR] Il manque le SDK .NET 10. Lance d'abord Lancer-KnfxHub.bat.

:fin
echo.
echo  Appuie sur une touche pour fermer cette fenetre.
pause >nul
