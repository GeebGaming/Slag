@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0" || exit /b 2
set "DEADLOCK_CI=1"
if not defined UNITY_EDITOR set "UNITY_EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.3.31f1\Editor\Unity.exe"
if not exist Logs mkdir Logs
if exist "Logs\Web-passed.txt" del /q "Logs\Web-passed.txt"
if exist "Logs\Web-passed.txt" goto failed
echo [1/4] Checking Editor, modules, package import and Unity scenes
call Validate-01.cmd
if errorlevel 1 goto failed
echo [2/4] Running Edit Mode tests
call :tests EditMode
if errorlevel 1 goto failed
echo [3/4] Running Play Mode tests
call :tests PlayMode
if errorlevel 1 goto failed
echo [4/4] Building Web player and checking ZIP structure
start "" /wait "%UNITY_EDITOR%" -batchmode -quit -projectPath "%CD%" -buildTarget WebGL -executeMethod Deadlock.Editor.WebBuild.Release -logFile "%CD%\Logs\Web.log"
if errorlevel 1 goto failed
if not exist "Logs\Web-passed.txt" goto failed
if not exist "Builds\Deadlock-Web.zip" goto failed
echo Verified build located in "%CD%\Builds\Deadlock-Web.zip"
echo Browser and physical device checks are still required. See Docs\Devices.md.
popd
pause
exit /b 0
:tests
if exist "Logs\%1.xml" del /q "Logs\%1.xml"
if exist "Logs\%1.xml" exit /b 2
start "" /wait "%UNITY_EDITOR%" -batchmode -runTests -testPlatform %1 -projectPath "%CD%" -buildTarget WebGL -testResults "%CD%\Logs\%1.xml" -logFile "%CD%\Logs\%1.log"
if errorlevel 1 exit /b 1
if not exist "Logs\%1.xml" exit /b 1
powershell.exe -NoProfile -NonInteractive -Command "$xml = [xml](Get-Content -LiteralPath './Logs/%1.xml' -Raw); $run = $xml.'test-run'; if ($run.result -ne 'Passed' -or [int]$run.passed -lt 1 -or [int]$run.failed -gt 0) { exit 1 }; Write-Output ($run.passed + ' checks passed')"
exit /b %ERRORLEVEL%
:failed
echo Stopped at the first failed step. Check the newest log in "%CD%\Logs".
echo Do not use any old ZIP until the new run succeeds.
popd
pause
exit /b 1
