@echo off
echo === NavisworksMCPBridge Deployment ===
echo.

:: Change to the script's own directory so the .csproj is found
cd /d "%~dp0"

:: Build the plugin
echo Building NavisworksMCPBridge...
dotnet build NavisworksMCPBridge.csproj -c Release /p:DeployToNavisworks=true

if %ERRORLEVEL% NEQ 0 (
    echo.
    echo BUILD FAILED! Check errors above.
    pause
    exit /b 1
)

echo.
echo === Deployment Complete ===
echo Plugin deployed to: C:\Program Files\Autodesk\Navisworks Manage 2026\Plugins\NavisworksMCPBridge\
echo.
echo Next steps:
echo 1. Restart Navisworks Manage 2026
echo 2. Go to Home tab ^> Windows ^> Dockable Windows ^> MCP Bridge
echo 3. The bridge will start automatically
echo.
pause
