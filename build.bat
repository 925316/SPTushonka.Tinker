@echo off
setlocal

cd /d "%~dp0"

set "CONFIG=Release"
set "SLN=SPTushonka.Tinker.sln"

where dotnet >nul 2>nul
if errorlevel 1 (
    echo [ERROR] dotnet not found in PATH
    pause
    exit /b 1
)

echo Building %SLN% (%CONFIG%)...
dotnet build "%SLN%" -c %CONFIG%
if errorlevel 1 (
    echo.
    echo [FAILED] Build failed, see errors above.
    pause
    exit /b 1
)

echo.
echo [DONE] output is in Build\%CONFIG%, laid out like the game root:
echo   Build\%CONFIG%\BepInEx\plugins\
echo   Build\%CONFIG%\SPT_Runtime\user\mods\
echo Copy its contents into the game folder.
pause
