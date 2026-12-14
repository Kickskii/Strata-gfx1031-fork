@echo off
setlocal EnableExtensions

set "HERE=%~dp0"
if "%HERE:~-1%"=="\" set "HERE=%HERE:~0,-1%"
set "DIST=%HERE%\.."

if not exist "%DIST%\amd_comgr.dll" call "%DIST%\unpack_comgr.bat" || exit /b 1
if not exist "%DIST%\strata.exe" call "%DIST%\unpack_comgr.bat" || exit /b 1

if not exist "%DIST%\amdhip64_7.dll" (
    echo [ERROR] Prebuilt HIP runtime not found at "%DIST%"
    exit /b 1
)

set "PATH=%DIST%;%DIST%\rocm\bin;%PATH%"

echo === [1/4] hip_nvfp4_rdna2.exe ===
"%HERE%\hip_nvfp4_rdna2.exe" || exit /b %ERRORLEVEL%

echo.
echo === [2/4] kv_stream_parity.exe ===
"%HERE%\kv_stream_parity.exe" || exit /b %ERRORLEVEL%

echo.
echo === [3/4] expdec_bench.exe (q5 2560x640 default sweep) ===
"%HERE%\expdec_bench.exe" || exit /b %ERRORLEVEL%

echo.
echo === [4/4] expdec_bench.exe (q4lite 2048x512 Swift-Qwen4-35B-A3B-GSQ-RCO-IQ3_S 8 layer pairs) ===
"%HERE%\expdec_bench.exe" 50 0 20 all def,dec:r2,dec:r1:w1,dec:r2:w1 real q4lite || exit /b %ERRORLEVEL%

echo.
echo ALL_HYBRID_TESTS_PASSED=1
exit /b 0
