@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 2
if not defined UNITY_EDITOR set "UNITY_EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.3.31f1\Editor\Unity.exe"
if not exist "%UNITY_EDITOR%" goto missing
if not exist "Logs" mkdir "Logs"
if exist "Logs\Windows-passed.txt" del /q "Logs\Windows-passed.txt"
if exist "Logs\Windows-passed.txt" goto failed
echo Checking the Deadlock project and building the Windows x64 player.
echo Keep the project closed in Unity. First import can take several minutes.
start "" /wait "%UNITY_EDITOR%" -batchmode -quit -projectPath "%CD%" -buildTarget win64 -executeMethod Deadlock.Editor.WindowsBuild.Release -logFile "%CD%\Logs\Windows.log"
if errorlevel 1 goto failed
if not exist "Logs\Windows-passed.txt" goto failed
findstr /B /C:"PASS Windows x64 " "Logs\Windows-passed.txt" >nul || goto failed
if not exist "Builds\Windows\Deadlock.exe" goto failed
if not exist "Builds\Windows\UnityPlayer.dll" goto failed
if not exist "Builds\Windows\Deadlock_Data\" goto failed
echo Build complete. Open "%CD%\Builds\Windows\Deadlock.exe" to play.
echo Keep all the files in that folder together.
start "" explorer.exe /select,"%CD%\Builds\Windows\Deadlock.exe"
popd
exit /b 0
:missing
echo Cannot find Unity at "%UNITY_EDITOR%".
echo Install Unity 6000.3.31f1 in Unity Hub or set UNITY_EDITOR to the full Unity.exe path.
popd
pause
exit /b 2
:failed
echo Windows build failed. Check your Unity license and close the project before retrying.
echo Review "%CD%\Logs\Windows.log" for the first error.
popd
pause
exit /b 1
