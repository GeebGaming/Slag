@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 2
if not exist "Logs" mkdir "Logs"
if exist "Logs\01-passed.txt" del /q "Logs\01-passed.txt"
if exist "Logs\01-passed.txt" goto stale
if not defined UNITY_EDITOR set "UNITY_EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.3.31f1\Editor\Unity.exe"
if not exist "%UNITY_EDITOR%" goto missing
echo Checking Deadlock with Unity 6000.3.31f1 and the Web build target.
echo First import can take several minutes. Keep this window open.
start "" /wait "%UNITY_EDITOR%" -batchmode -nographics -quit -projectPath "%CD%" -buildTarget WebGL -executeMethod Deadlock.Editor.FoundationCheck.Run -logFile "%CD%\Logs\01-editor.log"
set "RESULT=%ERRORLEVEL%"
if not "%RESULT%"=="0" goto failure
if not exist "Logs\01-passed.txt" goto failure
findstr /B /C:"PASS 01 " "Logs\01-passed.txt" >nul || goto failure
type "Logs\01-passed.txt"
echo Validation finished. The result is in Logs\01-passed.txt.
set "RESULT=0"
goto done
:missing
echo Unity could not be found at "%UNITY_EDITOR%".
echo Install the pinned Editor and Web Build Support in Unity Hub, or set UNITY_EDITOR to the Unity.exe path.
set "RESULT=2"
goto done
:stale
echo Cannot remove the old result. Make the Logs directory writable.
set "RESULT=2"
goto done
:failure
echo The Unity check did not pass. Close the project in Unity and check the license in Unity Hub.
echo See "%CD%\Logs\01-editor.log" for details.
if "%RESULT%"=="0" set "RESULT=1"
:done
popd
if not defined DEADLOCK_CI pause
exit /b %RESULT%
