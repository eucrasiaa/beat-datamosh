@echo off
rem Builds Datamosh.exe from this folder with the compiler that comes with Windows.
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /win32icon:app.ico /resource:redaction-10.ttf,redaction-10.ttf /resource:redaction-50.ttf,redaction-50.ttf /resource:middeko.png,middeko.png /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /out:..\Datamosh.exe Engine.cs Listen.cs Jobs.cs Latest.cs App.cs
pause
