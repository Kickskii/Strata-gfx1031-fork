@echo off
setlocal EnableExtensions

REM Command-line launcher for Windows HIP Strata Fork (GUI users: double-click StrataLauncher.exe)
REM Usage:
REM   launch_fork.bat <config.json> [port]

set "BIN=%~dp0"
if "%BIN:~-1%"=="\" set "BIN=%BIN:~0,-1%"
for %%I in ("%BIN%\..") do set "REPO=%%~fI"

set "CFG=%~1"
set "PORT=%~2"
if "%PORT%"=="" set "PORT=8179"

if "%CFG%"=="" (
    echo Usage: launch_fork.bat ^<config.json^> [port]
    echo Tip:   For a GUI with model selectors and all toggles, double-click StrataLauncher.exe
    exit /b 2
)
if not exist "%CFG%" (
    echo [ERROR] Config file not found: "%CFG%"
    exit /b 1
)

if not exist "%BIN%\amd_comgr.dll" call "%BIN%\unpack_comgr.bat" || exit /b 1
if not exist "%BIN%\strata.exe" call "%BIN%\unpack_comgr.bat" || exit /b 1

set "SERVER_PY=%REPO%\terminal\serve\server.py"
if not exist "%SERVER_PY%" (
    echo [ERROR] server.py not found at "%SERVER_PY%"
    exit /b 1
)

set "PY="
if defined STRATA_PYTHON if exist "%STRATA_PYTHON%" set "PY="%STRATA_PYTHON%""
if not defined PY if exist "%REPO%\terminal\python\python.exe" set "PY="%REPO%\terminal\python\python.exe""
if not defined PY if exist "%REPO%\terminal\.venv\Scripts\python.exe" set "PY="%REPO%\terminal\.venv\Scripts\python.exe""
if not defined PY if exist "%REPO%\.venv\Scripts\python.exe" set "PY="%REPO%\.venv\Scripts\python.exe""
if not defined PY (
    py -3 -c "import jinja2, numpy, yaml, regex, PIL, psutil, zstandard, requests" >nul 2>nul && set "PY=py -3"
)
if not defined PY (
    python -c "import jinja2, numpy, yaml, regex, PIL, psutil, zstandard, requests" >nul 2>nul && set "PY=python"
)

if not defined PY (
    echo [ERROR] Python 3.10+ with terminal\requirements.txt packages not found.
    echo         Run StrataLauncher.exe and click "Setup .venv", or set STRATA_PYTHON.
    exit /b 1
)

if not exist "%BIN%\logs" mkdir "%BIN%\logs"
set "STRATA_NO_PRESET=1"
set "PYTHONUTF8=1"
if not defined STRATA_ROCBLAS_TUNING if exist "%BIN%\gfx1031-mp20-rocblas-5.8.0.efafc1c1.txt" set "STRATA_ROCBLAS_TUNING=%BIN%"

echo Launching Strata via %CFG% at http://127.0.0.1:%PORT%/ (API: /v1)
%PY% "%SERVER_PY%" --engine strata --config "%CFG%" --host 127.0.0.1 --port %PORT% --offline --no-api-key
exit /b %ERRORLEVEL%
