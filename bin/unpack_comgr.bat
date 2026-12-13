@echo off
setlocal EnableExtensions

set "HERE=%~dp0"
if "%HERE:~-1%"=="\" set "HERE=%HERE:~0,-1%"
set "ZIP=%HERE%\amd_comgr.dll.zip"
set "DLL_ROOT=%HERE%\amd_comgr.dll"
set "DLL_ROCM=%HERE%\rocm\bin\amd_comgr.dll"

if not exist "%ZIP%" (
    echo [ERROR] "%ZIP%" not found.
    exit /b 1
)

if not exist "%DLL_ROOT%" (
    echo [unpack_comgr] Extracting amd_comgr.dll from "%ZIP%" ...
    tar -xf "%ZIP%" -C "%HERE%" 2>nul
    if not exist "%DLL_ROOT%" (
        powershell -NoProfile -ExecutionPolicy Bypass -Command "Expand-Archive -LiteralPath '%ZIP%' -DestinationPath '%HERE%' -Force" || exit /b 1
    )
)

if not exist "%DLL_ROCM%" (
    if not exist "%HERE%\rocm\bin" mkdir "%HERE%\rocm\bin"
    copy /Y "%DLL_ROOT%" "%DLL_ROCM%" >nul || exit /b 1
)

echo [unpack_comgr] amd_comgr.dll ready.
exit /b 0
