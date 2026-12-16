@echo off
setlocal EnableExtensions DisableDelayedExpansion
cd /d "%~dp0" || exit /b 1
if defined UNITY_EXE goto found
for /f "delims=" %%V in ('dir /ad /b /o-d "%ProgramFiles%\Unity\Hub\Editor\6000.6.*" 2^>nul') do (
    if not defined UNITY_EXE if exist "%ProgramFiles%\Unity\Hub\Editor\%%V\Editor\Unity.exe" set "UNITY_EXE=%ProgramFiles%\Unity\Hub\Editor\%%V\Editor\Unity.exe"
)
:found
if not defined UNITY_EXE goto missing
if not exist "%UNITY_EXE%" goto missing
set "LOG=Builds\Windows-build.log"
if not exist Builds mkdir Builds
if not exist Builds goto failed
set "DTM_BUILD_ID=%RANDOM%%RANDOM%%RANDOM%"
set "OUTPUT=Builds\Windows-%DTM_BUILD_ID%"
set "PACKAGE=Builds\DestroyTheMountain-Windows-%DTM_BUILD_ID%.zip"
if exist "%OUTPUT%" goto failed
if exist "%PACKAGE%" goto failed
echo Building Windows x64. Close this project in Unity before starting.
call :build
if "%errorlevel%"=="42" (
    echo Input System enabled. Restarting Unity...
    set "LOG=Builds\Windows-restart.log"
    call :build
)
if not "%errorlevel%"=="0" goto failed
if not exist "%OUTPUT%\BUILD_OK.txt" goto failed
if not exist "%OUTPUT%\DestroyTheMountain.exe" goto failed
if not exist "%PACKAGE%" goto failed
echo Launch: "%OUTPUT%\DestroyTheMountain.exe"
echo Share: "%PACKAGE%"
start "" explorer.exe /select,"%CD%\%PACKAGE%"
exit /b 0

:build
"%UNITY_EXE%" -batchmode -quit -projectPath "%CD%" -buildTarget Win64 -executeMethod DestroyTheMountain.Editor.PrototypeLauncher.BuildBatch -logFile "%CD%\%LOG%"
exit /b %errorlevel%

:missing
echo Install Unity 6000.6.x via Unity Hub or set UNITY_EXE to the editor executable path.
pause
exit /b 1

:failed
echo Build failed. Check "%LOG%" and verify Unity is closed.
pause
exit /b 1
