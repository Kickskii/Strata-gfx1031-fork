@echo off
setlocal
set "BIN=%~dp0"
set "PATH=%BIN%;%BIN%rocm\bin;%PATH%"
"%BIN%tune_rocblas.exe" %*
exit /b %ERRORLEVEL%
