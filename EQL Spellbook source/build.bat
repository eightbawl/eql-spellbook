@echo off
rem Builds EQL Spellbook.exe with the C# compiler that comes with Windows. Nothing to install.
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /target:winexe /codepage:65001 /win32icon:icon\app.ico /resource:icon\app.ico,app.ico /resource:voice\words.gz,words.gz /resource:voice\net.gz,net.gz /resource:voice\who.gz,who.gz /out:"EQL Spellbook.exe" /r:System.dll /r:System.Core.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll *.cs
if errorlevel 1 (echo It didn't build. The errors are above.) else (echo Done. EQL Spellbook.exe is in this folder.)
pause
