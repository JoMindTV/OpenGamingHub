# DS4Windows Nexus first-run bundle. SPDX-License-Identifier: GPL-3.0-or-later
$ErrorActionPreference = 'Stop'
try {
    $appRoot = Split-Path -Parent $PSScriptRoot
    $dotnet = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'
    $ready = $false
    if (Test-Path -LiteralPath $dotnet) {
        $runtimes = & $dotnet --list-runtimes
        $ready = ($LASTEXITCODE -eq 0) -and
            [bool]($runtimes -match '^Microsoft.WindowsDesktop.App 10\.0\.\d+ ') -and
            [bool]($runtimes -match '^Microsoft.NETCore.App 10\.0\.\d+ ')
    }
    if (-not $ready) {
        $installer = Join-Path $PSScriptRoot 'windowsdesktop-runtime-10.0.14-win-x64.exe'
        $expected = '337dacab1636219147b3fe75e451bf5b1c17bca2c86328266d40c4ad1ff0a1e8391c4746ca7a5b702b65b61e8bfe834566cfc1b548cc10aef90b441357b10b69'
        if ((Get-FileHash -LiteralPath $installer -Algorithm SHA512).Hash -ne $expected) { throw 'Microsoft runtime verification failed. Download the bundle again.' }
        $signature = Get-AuthenticodeSignature -LiteralPath $installer
        if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch '(^|,\s*)O=Microsoft Corporation(,|$)') {
            throw 'The Microsoft runtime installer signature could not be verified. Install the runtime from dotnet.microsoft.com, then run DS4Windows.exe.'
        }
        Write-Host 'Installing Microsoft .NET 10 Desktop Runtime. Windows may request administrator approval.'
        $process = Start-Process -FilePath $installer -ArgumentList '/install','/passive','/norestart' -Verb RunAs -Wait -PassThru
        if ($process.ExitCode -eq 3010) {
            Write-Host 'Runtime installed. Save your work and restart Windows, then run DS4Windows.exe.'
            exit 3010
        }
        if ($process.ExitCode -ne 0) { throw "Runtime setup did not finish (exit $($process.ExitCode))." }
    }
    Start-Process -FilePath (Join-Path $appRoot 'DS4Windows.exe') -WorkingDirectory $appRoot
} catch {
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}
