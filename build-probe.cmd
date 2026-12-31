@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /main:Probe /codepage:65001 /platform:x64 /optimize+ /out:Probe.exe Audio.cs Tray.cs Probe.cs

