@echo off
setlocal
cd /d "%~dp0" || exit /b 1
if defined UNITY_EXE goto found
for /f "delims=" %%V in ('dir /ad /b /o-d "%ProgramFiles%\Unity\Hub\Editor\6000.6.*" 2^>nul') do (
    if not defined UNITY_EXE if exist "%ProgramFiles%\Unity\Hub\Editor\%%V\Editor\Unity.exe" set "UNITY_EXE=%ProgramFiles%\Unity\Hub\Editor\%%V\Editor\Unity.exe"
)
:found
if not defined UNITY_EXE goto missing
if not exist "%UNITY_EXE%" goto missing
if not exist Builds mkdir Builds
echo Building Windows x64. Close this project in Unity before starting.
call :build
if "%errorlevel%"=="42" (
    echo Input System enabled. Restarting Unity...
    call :build
)
if not "%errorlevel%"=="0" goto failed
echo Build complete. Copy the entire new Windows folder to play.
start "" explorer.exe "%CD%\Builds"
exit /b 0

:build
"%UNITY_EXE%" -batchmode -quit -projectPath "%CD%" -buildTarget Win64 -executeMethod DestroyTheMountain.Editor.PrototypeLauncher.BuildBatch -logFile "%CD%\Builds\Windows-build.log"
exit /b %errorlevel%

:missing
echo Install Unity 6000.6.x via Unity Hub or set UNITY_EXE to the editor executable path.
pause
exit /b 1

:failed
echo Build failed. See Builds\Windows-build.log
pause
exit /b 1
