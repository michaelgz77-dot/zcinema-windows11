@echo off
setlocal
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /codepage:65001 /optimize+ /warnaserror+ /out:ZCinema-Win11.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll src\Setup.cs src\Safety.cs src\Audio.cs src\Program.cs
exit /b %errorlevel%
