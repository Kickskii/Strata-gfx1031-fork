@echo off
setlocal EnableExtensions

set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] .NET Framework 4.x csc.exe not found at "%CSC%"
    exit /b 1
)

set "HERE=%~dp0"
if "%HERE:~-1%"=="\" set "HERE=%HERE:~0,-1%"
for %%I in ("%HERE%\..\..") do set "ROOT=%%~fI"

if not exist "%ROOT%\bin" mkdir "%ROOT%\bin"

"%CSC%" /nologo /optimize+ /target:winexe /out:"%ROOT%\bin\StrataLauncher.exe" ^
    /reference:System.dll ^
    /reference:System.Drawing.dll ^
    /reference:System.Windows.Forms.dll ^
    /reference:System.Web.Extensions.dll ^
    "%HERE%\StrataLauncher.cs" || exit /b %ERRORLEVEL%

echo Built "%ROOT%\bin\StrataLauncher.exe" successfully.
exit /b 0
