@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /win32icon:app.ico /out:MultiRoblox.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /resource:fonts\Mitr-Regular.ttf,Mitr-Regular.ttf /resource:fonts\Mitr-SemiBold.ttf,Mitr-SemiBold.ttf /resource:fonts\OFL.txt,OFL.txt MultiRoblox.cs
