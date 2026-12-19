@echo off
setlocal
cd /d "%~dp0"
set "CXX=cl /nologo /std:c++17 /utf-8 /permissive- /O2 /W3 /EHsc /MT /Gy /Gw /DNDEBUG /D_UNICODE /DUNICODE /DNOMINMAX /D_WIN32_WINNT=0x0A00 /Fo:build\"
set "LIBS=User32.lib Shell32.lib Advapi32.lib Gdi32.lib Ole32.lib Wtsapi32.lib PowrProf.lib winsqlite3.lib windowsapp.lib Version.lib /link /opt:ref /opt:icf /dynamicbase /nxcompat"
if "%~1"=="test" goto tests
if "%~1"=="Engine" goto engine
if "%~1"=="Bridge" goto bridge
if "%~1"=="Dashboard" goto dashboard
if "%~1"=="Launcher" goto launcher
if "%~1"=="Removal" goto removal
exit /b 2
:tests
%CXX% tests\engine.cpp /Fe:build\engine-tests.exe %LIBS% || exit /b 1
build\engine-tests.exe
exit /b %errorlevel%
:engine
rc /nologo /fo build\app.res build\app.rc || exit /b 1
%CXX% /Zc:twoPhase- native\main.cpp build\app.res /Fe:dist\ScreenTree.Engine.exe %LIBS% /subsystem:windows /manifest:embed /manifestinput:native\app.manifest
exit /b %errorlevel%
:bridge
rc /nologo /fo build\bridge.res native\bridge.rc || exit /b 1
%CXX% native\bridge.cpp build\bridge.res /Fe:dist\ScreenTree.Bridge.exe %LIBS% /subsystem:console
exit /b %errorlevel%
:dashboard
call ui\build.cmd
exit /b %errorlevel%
:launcher
"%CSC%" /nologo /deterministic /target:winexe /platform:x64 /codepage:65001 /optimize+ /win32icon:native\ScreenTree.ico /out:dist\ScreenTree.exe /r:System.Windows.Forms.dll native\Launcher.cs build\Version.cs
exit /b %errorlevel%
:removal
"%CSC%" /nologo /deterministic /target:winexe /platform:x64 /codepage:65001 /optimize+ /define:REMOVE_ONLY /win32icon:native\ScreenTree.ico /out:dist\ScreenTree.Setup.exe /r:System.Windows.Forms.dll,Microsoft.CSharp.dll,System.Core.dll setup\Setup.cs ui\SignIn.cs build\Version.cs
exit /b %errorlevel%
