@echo off
rem Build game Windows khong can mo Unity (batchmode). Dong Unity truoc khi chay.
rem Ket qua: Builds\Windows\ShadowKnight.exe va Builds\ShadowKnight-Windows.zip
setlocal
set "UNITY=D:\Unity Editor\6000.5.0f1\Editor\Unity.exe"
set "PROJECT=%~dp0"
set "LOG=%~dp0Logs\build_windows.log"
set "TEMP=D:\UnityTemp"
set "TMP=D:\UnityTemp"
if not exist "D:\UnityTemp" mkdir "D:\UnityTemp"

tasklist /FI "IMAGENAME eq Unity.exe" | find /I "Unity.exe" >nul && (
  echo Unity dang mo. Hay dong Unity roi chay lai.
  pause
  exit /b 1
)

echo Dang build Shadow Knight cho Windows (vai phut)...
"%UNITY%" -batchmode -nographics -quit -projectPath "%PROJECT%." -executeMethod LuHanh.EditorTools.BuildScript.BuildWindows -logFile "%LOG%"
if not exist "%~dp0Builds\Windows\ShadowKnight.exe" (
  echo Build that bai. Xem log: %LOG%
  pause
  exit /b 1
)

echo Dang nen file zip...
powershell -NoProfile -Command "Compress-Archive -Path '%~dp0Builds\Windows\*' -DestinationPath '%~dp0Builds\ShadowKnight-Windows.zip' -Force"
echo Xong! Game: %~dp0Builds\Windows\ShadowKnight.exe
echo File zip: %~dp0Builds\ShadowKnight-Windows.zip
explorer "%~dp0Builds"
pause
