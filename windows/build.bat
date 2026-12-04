@echo off
chcp 65001 >nul
rem Baut Trinkerinnerung.exe mit dem in Windows enthaltenen C#-Compiler, installiert und startet sie.
cd /d "%~dp0"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo C#-Compiler nicht gefunden. Bitte .NET Framework 4.x aktivieren:
    echo Systemsteuerung - Programme - Windows-Features aktivieren - .NET Framework 4.8
    pause
    exit /b 1
)

echo Kompiliere ...
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /out:Trinkerinnerung.exe ^
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
    Trinkerinnerung.cs
if errorlevel 1 (
    echo.
    echo Beim Kompilieren ist ein Fehler aufgetreten.
    pause
    exit /b 1
)

set "DEST=%LOCALAPPDATA%\Trinkerinnerung"
if not exist "%DEST%" mkdir "%DEST%"
taskkill /im Trinkerinnerung.exe /f >nul 2>&1
timeout /t 1 /nobreak >nul
copy /y Trinkerinnerung.exe "%DEST%\Trinkerinnerung.exe" >nul

echo Fertig: %DEST%\Trinkerinnerung.exe
start "" "%DEST%\Trinkerinnerung.exe"
echo Der Wassertropfen erscheint jetzt unten rechts im Infobereich der Taskleiste.
echo (Ggf. ueber den kleinen Pfeil ^ einblenden und in die Taskleiste ziehen.)
pause
