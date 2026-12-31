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

REM Ship the OFL faces beside the exe so Fonts.cs can load them at runtime.
if not exist "%ROOT%\bin\fonts" mkdir "%ROOT%\bin\fonts"
copy /Y "%HERE%\fonts\*.ttf" "%ROOT%\bin\fonts\" >nul
REM Ship optional Share Card background image(s) beside the exe.
if exist "%HERE%\assets" (
    if not exist "%ROOT%\bin\assets" mkdir "%ROOT%\bin\assets"
    copy /Y "%HERE%\assets\*.*" "%ROOT%\bin\assets\" >nul 2>nul
)

set "ICON_ARG="
if exist "%HERE%\assets\notensorstrata.ico" set ICON_ARG=/win32icon:"%HERE%\assets\notensorstrata.ico"

"%CSC%" /nologo /optimize+ /codepage:65001 /target:winexe %ICON_ARG% /out:"%ROOT%\bin\StrataLauncher.exe" ^
    /reference:System.dll ^
    /reference:System.Drawing.dll ^
    /reference:System.Windows.Forms.dll ^
    /reference:System.Web.Extensions.dll ^
    /reference:System.IO.Compression.dll ^
    /reference:System.IO.Compression.FileSystem.dll ^
    "%HERE%\StrataLauncher.cs" ^
    "%HERE%\src\Theme.cs" ^
    "%HERE%\src\Fonts.cs" ^
    "%HERE%\src\Ui.cs" ^
    "%HERE%\src\LogPanel.cs" ^
    "%HERE%\src\HardwareArt.cs" ^
    "%HERE%\src\MachineGraph.cs" ^
    "%HERE%\src\ExpertHexMap.cs" ^
    "%HERE%\src\ConsoleWidgets.cs" ^
    "%HERE%\src\ConsoleHardwarePane.cs" ^
    "%HERE%\src\ModelCard.cs" ^
    "%HERE%\src\GuideCard.cs" ^
    "%HERE%\src\LargePages.cs" ^
    "%HERE%\src\WizardPaint.cs" ^
    "%HERE%\src\WizardLoc.cs" ^
    "%HERE%\src\GettingStartedScreen.cs" ^
    "%HERE%\src\GettingStartedScreenPaint.cs" ^
    "%HERE%\src\ShareCardAndBench.cs" ^
    "%HERE%\src\Phase1Setup.cs" ^
    "%HERE%\src\LaunchedScreen.cs" || exit /b %ERRORLEVEL%

echo Built "%ROOT%\bin\StrataLauncher.exe" successfully.
exit /b 0