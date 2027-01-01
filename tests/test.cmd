@echo off
setlocal
cd /d "%~dp0.."
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /codepage:65001 /warnaserror+ /out:Probe.exe /main:ZCinema.Probe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll src\Setup.cs src\Safety.cs src\Audio.cs src\Program.cs tests\Probe.cs
if errorlevel 1 exit /b 1
Probe.exe %*
exit /b %errorlevel%
