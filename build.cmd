@echo off
setlocal
cd /d "%~dp0"
set "VS="
for /f "delims=" %%V in ('call "%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath') do set "VS=%%V"
if not defined VS set "VS=%ProgramFiles(x86)%\Microsoft Visual Studio\2019\BuildTools"
call "%VS%\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1
if not exist build mkdir build
if not exist dist mkdir dist
set "CSC=%VS%\MSBuild\Current\Bin\Roslyn\csc.exe"
"%CSC%" /nologo /target:exe /platform:x64 /codepage:65001 /optimize+ /out:build\ScreenTree.Updater.exe /r:System.Web.Extensions.dll,System.Core.dll update\*.cs || exit /b 1
build\ScreenTree.Updater.exe %*
exit /b %errorlevel%
