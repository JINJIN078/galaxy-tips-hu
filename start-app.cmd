@echo off
setlocal
title Galaxy Tips Hub - Server
cd /d "%~dp0"

echo ==================================================
echo   Galaxy Tips Hub (Liquid Glass + Gemini API)
echo ==================================================
echo.

if "%GEMINI_API_KEY%"=="" (
  echo [Thong tin] Chua dat GEMINI_API_KEY - app chay che do goi y noi bo.
  echo             Neu muon bat Gemini 4 Hydrogen Live:
  echo             set GEMINI_API_KEY=YOUR_KEY
) else (
  echo [OK] Da nhan GEMINI_API_KEY - san sang Gemini 4 Hydrogen Live!
)

echo.
echo Dang build du an (Release)...
dotnet build -c Release --nologo
if errorlevel 1 (
  echo [LOI] Build that bai. Hay kiem tra thong bao o tren.
  pause
  exit /b 1
)

echo.
echo Dang mo server tai http://localhost:5188 ...
echo (Nhan Ctrl+C de tat server)
echo.

start "" /b powershell -NoProfile -Command "for($i=0;$i -lt 30;$i++){try{(Invoke-WebRequest -UseBasicParsing 'http://localhost:5188/health' -TimeoutSec 1)|Out-Null; Start-Process 'http://localhost:5188'; break}catch{Start-Sleep -Milliseconds 400}}"
dotnet run -c Release --no-build --urls "http://localhost:5188"
pause
