@echo off
setlocal EnableExtensions

set "HERE=%~dp0"
if "%HERE:~-1%"=="\" set "HERE=%HERE:~0,-1%"
set "ZIP=%HERE%\amd_comgr.dll.zip"
set "DLL_ROOT=%HERE%\amd_comgr.dll"
set "DLL_ROCM=%HERE%\rocm\bin\amd_comgr.dll"
set "EXE_ZIP=%HERE%\strata.exe.zip"
set "EXE_BIN=%HERE%\strata.exe"
set "TEST_ZIP=%HERE%\tests\hip_prefill_rocblas_gemm.exe.zip"
set "TEST_BIN=%HERE%\tests\hip_prefill_rocblas_gemm.exe"

if not exist "%ZIP%" (
    echo [ERROR] "%ZIP%" not found.
    exit /b 1
)

if not exist "%DLL_ROOT%" (
    echo [unpack] Extracting amd_comgr.dll from "%ZIP%" ...
    tar -xf "%ZIP%" -C "%HERE%" 2>nul
    if not exist "%DLL_ROOT%" (
        powershell -NoProfile -ExecutionPolicy Bypass -Command "Expand-Archive -LiteralPath '%ZIP%' -DestinationPath '%HERE%' -Force" || exit /b 1
    )
)

if not exist "%DLL_ROCM%" (
    if not exist "%HERE%\rocm\bin" mkdir "%HERE%\rocm\bin"
    copy /Y "%DLL_ROOT%" "%DLL_ROCM%" >nul || exit /b 1
)

if not exist "%EXE_BIN%" if exist "%EXE_ZIP%" (
    echo [unpack] Extracting strata.exe from "%EXE_ZIP%" ...
    tar -xf "%EXE_ZIP%" -C "%HERE%" 2>nul
    if not exist "%EXE_BIN%" (
        powershell -NoProfile -ExecutionPolicy Bypass -Command "Expand-Archive -LiteralPath '%EXE_ZIP%' -DestinationPath '%HERE%' -Force" || exit /b 1
    )
)

if not exist "%TEST_BIN%" if exist "%TEST_ZIP%" (
    echo [unpack] Extracting tests\hip_prefill_rocblas_gemm.exe from "%TEST_ZIP%" ...
    tar -xf "%TEST_ZIP%" -C "%HERE%\tests" 2>nul
    if not exist "%TEST_BIN%" (
        powershell -NoProfile -ExecutionPolicy Bypass -Command "Expand-Archive -LiteralPath '%TEST_ZIP%' -DestinationPath '%HERE%\tests' -Force" || exit /b 1
    )
)

echo [unpack] Runtime binaries ready (amd_comgr.dll + strata.exe).
exit /b 0
