@echo off
chcp 65001 >nul
rem Builds StayHydrated.exe with the C# compiler that ships with Windows, installs and starts it.
cd /d "%~dp0"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo C# compiler not found. Please enable .NET Framework 4.x:
    echo Control Panel - Programs - Turn Windows features on or off - .NET Framework 4.8
    pause
    exit /b 1
)

echo Compiling ...
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /out:StayHydrated.exe ^
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
    StayHydrated.cs Strings.cs
if errorlevel 1 (
    echo.
    echo Compilation failed.
    pause
    exit /b 1
)

set "DEST=%LOCALAPPDATA%\StayHydrated"
if not exist "%DEST%" mkdir "%DEST%"
taskkill /im StayHydrated.exe /f >nul 2>&1
timeout /t 1 /nobreak >nul
copy /y StayHydrated.exe "%DEST%\StayHydrated.exe" >nul

echo Done: %DEST%\StayHydrated.exe
start "" "%DEST%\StayHydrated.exe"
echo The water drop now appears in the notification area (bottom right).
echo (You may need to click the small arrow ^ to show it.)
pause
