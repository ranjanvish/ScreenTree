@echo off
setlocal
cd /d "%~dp0.."
if not defined VS set "VS=%ProgramFiles(x86)%\Microsoft Visual Studio\2019\BuildTools"
set "FW=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
"%VS%\MSBuild\Current\Bin\Roslyn\csc.exe" /nologo /target:winexe /platform:x64 /codepage:65001 /optimize+ /win32icon:native\ScreenTree.ico /out:ScreenTree-Setup.exe /lib:"%FW%" /r:System.Windows.Forms.dll,Microsoft.CSharp.dll,System.Core.dll /resource:dist\ScreenTree.exe,item0 /resource:dist\ScreenTree.Dashboard.exe,item1 /resource:dist\ScreenTree.Bridge.exe,item2 /resource:dist\extension\manifest.json,item3 /resource:dist\extension\worker.js,item4 /resource:dist\ScreenTree.ico,item5 /resource:dist\ScreenTree.Engine.exe,item6 /resource:dist\version.json,item7 setup\Setup.cs ui\SignIn.cs build\Version.cs
exit /b %errorlevel%
