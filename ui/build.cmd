@echo off
setlocal
cd /d "%~dp0.."
if not defined VS set "VS=%ProgramFiles(x86)%\Microsoft Visual Studio\2019\BuildTools"
set "FW=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
"%VS%\MSBuild\Current\Bin\Roslyn\csc.exe" /nologo /target:winexe /platform:x64 /langversion:7.3 /codepage:65001 /optimize+ /resource:ui\Theme.xaml,Theme.xaml /resource:native\ScreenTree.ico,Mark.ico /win32icon:native\ScreenTree.ico /out:dist\ScreenTree.Dashboard.exe /lib:"%FW%","%FW%\WPF" /r:Microsoft.CSharp.dll,PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Web.Extensions.dll,System.Drawing.dll,System.Core.dll ui\*.cs build\Version.cs /deterministic
exit /b %errorlevel%
