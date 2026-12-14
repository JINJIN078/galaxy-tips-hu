@echo off
setlocal
cd /d "%~dp0"
set "APK=%~dp0dist\GalaxyTipsHub.apk"
set "ADB_DL=%USERPROFILE%\Downloads\platform-tools-latest-windows\platform-tools\adb.exe"

if not exist "%APK%" (
  echo [LOI] Khong tim thay file %APK%
  pause
  exit /b 1
)

where adb >nul 2>nul
if %errorlevel%==0 (
  set "ADB_EXE=adb"
) else if exist "%ADB_DL%" (
  set "ADB_EXE=%ADB_DL%"
) else (
  echo [LOI] Khong tim thay adb.exe. Hay chep file sau vao dien thoai Samsung de cai thu cong:
  echo %APK%
  pause
  exit /b 1
)

echo Dang kiem tra ket noi dien thoai Samsung qua USB Debugging...
"%ADB_EXE%" devices
echo.
echo Dang cai dat GalaxyTipsHub.apk len dien thoai...
"%ADB_EXE%" install -r "%APK%"
if errorlevel 1 (
  echo.
  echo [HUONG DAN] Neu chua thay thiet bi hoac bao unauthorized:
  echo  1. Tren Samsung: Cai dat - Thong tin dien thoai - Thong tin phan mem - Cham 7 lan "So hieu ban tao"
  echo  2. Vao Tuy chon nha phat trien - Bat "Go loi USB (USB debugging)"
  echo  3. Cam cap USB va bam "Cho phep" tren man hinh dien thoai, sau do chay lai file nay.
  pause
  exit /b 1
)

echo.
echo [THANH CONG] Da cai xong Galaxy Tips Hub! Dang mo app tren dien thoai...
"%ADB_EXE%" shell am start -n com.galaxytipshub.app/.MainActivity
pause
