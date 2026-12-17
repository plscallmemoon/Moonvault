@echo off
rem Baut Moonvault.exe mit dem in Windows enthaltenen .NET-Framework-Compiler
cd /d "%~dp0"
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /target:winexe /out:Moonvault.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll Core.cs Ui.cs
pause
