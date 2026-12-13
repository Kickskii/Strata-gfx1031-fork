@echo off
setlocal EnableExtensions

set "HERE=%~dp0"
if "%HERE:~-1%"=="\" set "HERE=%HERE:~0,-1%"
set "DIST=%HERE%\.."

if not exist "%DIST%\amd_comgr.dll" (
    call "%DIST%\unpack_comgr.bat" || exit /b 1
)

if not exist "%DIST%\amdhip64_7.dll" (
    echo [ERROR] Prebuilt HIP runtime not found at "%DIST%"
    exit /b 1
)

set "PATH=%DIST%;%DIST%\rocm\bin;%PATH%"

echo === [1/3] hip_nvfp4_rdna2.exe ===
"%HERE%\hip_nvfp4_rdna2.exe" || exit /b %ERRORLEVEL%

echo.
echo === [2/3] kv_stream_parity.exe ===
"%HERE%\kv_stream_parity.exe" || exit /b %ERRORLEVEL%

echo.
echo === [3/3] expdec_bench.exe ===
"%HERE%\expdec_bench.exe" || exit /b %ERRORLEVEL%

echo.
echo ALL_HYBRID_TESTS_PASSED=1
exit /b 0
