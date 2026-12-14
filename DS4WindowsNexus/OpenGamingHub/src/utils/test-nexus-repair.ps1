# Extract real installer functions without executing any installation code.
param([string]$BackendScript = "$PSScriptRoot/../extras/install-viiper-backend.ps1",
      [string]$PackageExecutable)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$tokens = $null; $errors = $null
$ast = [Management.Automation.Language.Parser]::ParseFile(
    (Resolve-Path $BackendScript).Path, [ref]$tokens, [ref]$errors)
if ($errors.Count) { throw ($errors | Out-String) }
foreach ($name in @('ConvertTo-VersionFromObject', 'Get-UsbipUninstallEntry', 'Remove-ForeignViiperInstallations', 'Test-RecognizedProductExecutable')) {
    $node = $ast.Find({ param($n)
        $n -is [Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $name
    }, $true)
    Invoke-Expression $node.Extent.Text
}
$script:CanonicalUsbipPath = Join-Path ([IO.Path]::GetTempPath()) 'USBip/usbip.exe'
$directory = Split-Path $script:CanonicalUsbipPath
function Get-UsbipUninstallRecords { $script:Records }
function Assert([bool]$value, [string]$message) { if (-not $value) { throw $message } }
function Expect-Failure([scriptblock]$action, [string]$pattern) {
    $failure = $null
    try { & $action | Out-Null } catch { $failure = $_.Exception.Message }
    Assert ($failure -like $pattern) "Expected '$pattern'; got '$failure'"
}
$count = 0
foreach ($version in @('0.9.7.7', '0.9.8.1')) {
    foreach ($name in @("USBip version $version", "USBip $version")) {
        $script:Records = @([pscustomobject]@{ DisplayVersion=$version; DisplayName=$name;
            Publisher='usbip-win2'; InstallLocation=$directory; PSPath='exact-appid' })
        Assert ($null -ne (Get-UsbipUninstallEntry ([Version]$version))) 'Official package rejected'
        $count++
    }
}
$script:Records[0].Publisher = 'Other publisher'
Expect-Failure { Get-UsbipUninstallEntry ([Version]'0.9.8.1') } '*publisher=*Other publisher*'
$count++
$script:Records[0].Publisher = 'usbip-win2'
$script:Records[0].DisplayName = 'USBip 0.9.7.7'
Expect-Failure { Get-UsbipUninstallEntry ([Version]'0.9.8.1') } '*unexpected package*'
$count++
$script:Records[0].DisplayName = 'USBip 0.9.8.1'
$script:Records[0].InstallLocation = '/unexpected'
Expect-Failure { Get-UsbipUninstallEntry ([Version]'0.9.8.1') } '*outside*canonical*'
$count++
$script:Records[0].InstallLocation = $directory
$script:Records = @($script:Records[0], $script:Records[0])
Expect-Failure { Get-UsbipUninstallEntry ([Version]'0.9.8.1') } '*Multiple uninstall records*'
$count++

if ($PackageExecutable) {
    Assert (Test-RecognizedProductExecutable $PackageExecutable 'DS4Windows') 'Published Nexus executable is not recognized by its installer'
    $count++
}
$script:InstallDir = '/managed'
function Write-SetupLog { param($message, $color) }
function Test-SetupUnattended { $true }
function Test-KnownPortableViiperPath { param($path) $path -eq '/portable/viiper.exe' }
function Test-RecognizedProductExecutable { param($path, $product) $false }
function Get-ForeignViiperProcesses { $script:Foreign }
function Disable-ViiperStartup { $script:Disabled++ }
function Get-CimInstance { param($ClassName, $Filter, $ErrorAction) $script:Current }
function Invoke-CimMethod {
    param($InputObject, $MethodName, $Arguments, $ErrorAction)
    $script:Stopped++; $script:Foreign = @()
    [pscustomobject]@{ ReturnValue = 0 }
}
function Remove-Item { throw 'Repair must not delete foreign files' }
$script:Foreign = @([pscustomobject]@{ ProcessId=123; ExecutablePath='/portable/viiper.exe' })
$script:Current = $script:Foreign[0]
$script:Disabled = 0; $script:Stopped = 0
$StopConflictingViiper = $false
Expect-Failure { Remove-ForeignViiperInstallations } '*Unattended*'
Assert ($script:Stopped -eq 0 -and $script:Disabled -eq 0) 'No-consent repair mutated state'
$count++
$StopConflictingViiper = $true
Remove-ForeignViiperInstallations
Assert ($script:Stopped -eq 1 -and $script:Foreign.Count -eq 0) 'Approved conflict was not stopped'
$count++
$script:Foreign = @([pscustomobject]@{ ProcessId=123; ExecutablePath=$null })
Expect-Failure { Remove-ForeignViiperInstallations } '*Cannot verify*'
Assert ($script:Stopped -eq 1) 'Unknown process was stopped'
$count++
$script:Foreign = @([pscustomobject]@{ ProcessId=123; ExecutablePath='/portable/viiper.exe' })
$script:Current = [pscustomobject]@{ ProcessId=123; ExecutablePath='/unrelated.exe' }
Expect-Failure { Remove-ForeignViiperInstallations } '*identity changed*'
Assert ($script:Stopped -eq 1) 'Reused PID was stopped'
$count++
Write-Output "Passed $count Nexus repair regression checks. No system state was changed."
