@echo off
call "%~dp0build.cmd" update %*
exit /b %errorlevel%
