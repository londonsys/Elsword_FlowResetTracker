@echo off
cd /d "%~dp0"
for %%D in (bin obj publish) do (
    if exist "%%D" rmdir /s /q "%%D"
    if exist "%%D" (
        echo Could not delete %%D. Close FlowReset and try again.
        pause
        exit /b 1
    )
)
dotnet publish FlowReset.csproj -c Release -r win-x64 --self-contained true -o publish
if errorlevel 1 (
    pause
    exit /b 1
)
if not exist "publish\FlowReset.exe" (
    echo ERROR: Published EXE missing.
    pause
    exit /b 1
)
for /r publish %%F in (*.pdb) do del /q "%%F"
echo Build successful. Open publish\FlowReset.exe.
pause
