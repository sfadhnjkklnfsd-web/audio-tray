@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /codepage:65001 /platform:x64 /optimize+ /out:AudioTray.exe Audio.cs Tray.cs
