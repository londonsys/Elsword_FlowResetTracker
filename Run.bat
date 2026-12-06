@echo off
cd /d "%~dp0"
start "" "publish\FlowReset.exe"
if errorlevel 1 pause
