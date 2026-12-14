@echo off
setlocal EnableExtensions

set "TARGET_SID=%~1"
if "%TARGET_SID%"=="" (
    for /f "tokens=2 delims=," %%S in ('whoami /user /fo csv /nh 2^>nul') do set "TARGET_SID=%%~S"
)
if "%TARGET_SID%"=="" (
    echo [error] Could not resolve current user SID via whoami.
    exit /b 1
)

whoami /priv | findstr /i "SeLockMemoryPrivilege" >nul 2>&1
if %ERRORLEVEL%==0 (
    echo [ok] SeLockMemoryPrivilege is already active in your current logon token.
    echo      2 MiB Windows Large Pages are ready for Strata.
    exit /b 0
)

net session >nul 2>&1
if not %ERRORLEVEL%==0 (
    echo [uac] Requesting Administrator elevation to grant SeLockMemoryPrivilege to %TARGET_SID%...
    powershell -NoProfile -Command "$p = Start-Process -FilePath '%~f0' -ArgumentList '%TARGET_SID%' -Verb RunAs -Wait -PassThru; exit $p.ExitCode"
    exit /b %ERRORLEVEL%
)

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
    "$sid = '*%TARGET_SID%';" ^
    "$id = [Guid]::NewGuid().ToString('N');" ^
    "$cfg = Join-Path $env:TEMP ('strata_lp_' + $id + '.cfg');" ^
    "$inf = Join-Path $env:TEMP ('strata_lp_' + $id + '.inf');" ^
    "$sdb = Join-Path $env:TEMP ('strata_lp_' + $id + '.sdb');" ^
    "$log = Join-Path $env:TEMP ('strata_lp_' + $id + '.log');" ^
    "try {" ^
    "  & secedit.exe /export /cfg $cfg /areas USER_RIGHTS | Out-Null;" ^
    "  if ($LASTEXITCODE -ne 0 -or -not (Test-Path $cfg)) { throw 'secedit /export failed' }" ^
    "  $lines = Get-Content -LiteralPath $cfg -Encoding Unicode;" ^
    "  $out = New-Object System.Collections.Generic.List[string];" ^
    "  $found = $false; $already = $false; $inPriv = $false;" ^
    "  foreach ($line in $lines) {" ^
    "    if ($line -match '^\[Privilege Rights\]\s*$') { $inPriv = $true; $out.Add($line); continue }" ^
    "    if ($inPriv -and $line -match '^\[') { if (-not $found) { $out.Add('SeLockMemoryPrivilege = ' + $sid); $found = $true }; $inPriv = $false }" ^
    "    if ($line -match '^\s*SeLockMemoryPrivilege\s*=\s*(.*)$') {" ^
    "      $found = $true;" ^
    "      $cur = $Matches[1].Trim();" ^
    "      $parts = @($cur -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ -ne '' });" ^
    "      if ($parts -contains $sid) { $already = $true; $out.Add($line) }" ^
    "      else { $parts += $sid; $out.Add('SeLockMemoryPrivilege = ' + ($parts -join ',')) }" ^
    "      continue" ^
    "    }" ^
    "    $out.Add($line)" ^
    "  }" ^
    "  if (-not $found) { if (-not $inPriv) { $out.Add('[Privilege Rights]') }; $out.Add('SeLockMemoryPrivilege = ' + $sid) }" ^
    "  [System.IO.File]::WriteAllLines($inf, $out, [System.Text.Encoding]::Unicode);" ^
    "  if (-not $already) {" ^
    "    & secedit.exe /configure /db $sdb /cfg $inf /areas USER_RIGHTS /log $log /quiet | Out-Null;" ^
    "    if ($LASTEXITCODE -ne 0) { throw ('secedit /configure failed with exit ' + $LASTEXITCODE) }" ^
    "    Write-Host '[ok] SeLockMemoryPrivilege granted to' $sid;" ^
    "    Write-Host '[action] Sign out and sign back in (or reboot) to activate 2 MiB Large Pages in your Windows token.';" ^
    "  } else {" ^
    "    Write-Host '[ok] SeLockMemoryPrivilege is already in local security policy for' $sid;" ^
    "    Write-Host '[action] Sign out and sign back in (or reboot) so your active token picks it up.';" ^
    "  }" ^
    "} finally {" ^
    "  Remove-Item -Force -ErrorAction SilentlyContinue $cfg,$inf,$sdb,$log" ^
    "}"
if %ERRORLEVEL% neq 0 (
    echo [error] Failed to configure SeLockMemoryPrivilege.
    exit /b 1
)
exit /b 0
