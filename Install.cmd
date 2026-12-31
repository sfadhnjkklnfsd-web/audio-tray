@echo off
setlocal
cd /d "%~dp0"
if not exist AudioTray.exe call build.cmd
if not exist AudioTray.exe goto fail
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $dir=Join-Path $env:LOCALAPPDATA 'AudioTray'; New-Item -ItemType Directory -Force -Path $dir | Out-Null; $exe=Join-Path $dir 'AudioTray.exe'; if((Resolve-Path '.\AudioTray.exe').Path -ne $exe){Copy-Item -LiteralPath '.\AudioTray.exe' -Destination $exe -Force}; $link=Join-Path ([Environment]::GetFolderPath('Startup')) 'AudioTray.lnk'; $s=(New-Object -ComObject WScript.Shell).CreateShortcut($link); $s.TargetPath=$exe; $s.WorkingDirectory=$dir; $s.Save(); Start-Process -FilePath $exe -WindowStyle Hidden"
if errorlevel 1 goto fail
exit /b 0
:fail
echo Installation failed. Close AudioTray and try again.
pause
exit /b 1
