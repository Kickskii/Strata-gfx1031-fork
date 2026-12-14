@echo off
setlocal EnableExtensions

set "SCRIPT_DIR=%~dp0"
set "PS1=%SCRIPT_DIR%enable_large_pages.ps1"
if not exist "%PS1%" (
    echo [error] Missing "%PS1%"
    exit /b 1
)

set "DRY_ARG="
set "TARGET_SID="
:parse_args
if "%~1"=="" goto args_done
if /i "%~1"=="--dry-run" (
    set "DRY_ARG=-DryRun"
    shift
    goto parse_args
)
if "%TARGET_SID%"=="" set "TARGET_SID=%~1"
shift
goto parse_args
:args_done

if "%TARGET_SID%"=="" (
    for /f "tokens=2 delims=," %%S in ('whoami /user /fo csv /nh 2^>nul') do set "TARGET_SID=%%~S"
)

if defined DRY_ARG (
    powershell -NoProfile -ExecutionPolicy Bypass -File "%PS1%" -TargetSid "%TARGET_SID%" -DryRun
    exit /b %ERRORLEVEL%
)

whoami /groups | findstr /c:"S-1-16-12288" /c:"S-1-16-16384" >nul 2>&1
if %ERRORLEVEL%==0 (
    powershell -NoProfile -ExecutionPolicy Bypass -File "%PS1%" -TargetSid "%TARGET_SID%"
    exit /b %ERRORLEVEL%
)

echo [uac] Requesting Administrator elevation for %TARGET_SID%...
powershell -NoProfile -Command "$p = Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoProfile','-ExecutionPolicy','Bypass','-File','\"%PS1%\"','-TargetSid','\"%TARGET_SID%\"') -Verb RunAs -Wait -PassThru; exit $p.ExitCode"
exit /b %ERRORLEVEL%
