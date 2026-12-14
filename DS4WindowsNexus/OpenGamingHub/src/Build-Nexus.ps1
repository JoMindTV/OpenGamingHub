param([switch]$SelfContained, [switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $project = 'DS4Windows/DS4WinWPF.csproj'
    $destination = Join-Path $PSScriptRoot 'artifacts/Nexus-win-x64'
    $runtimeMode = if ($SelfContained) { 'true' } else { 'false' }
    dotnet publish $project -c Release -p:Platform=x64 -r win-x64 --self-contained $runtimeMode -o $destination
    if ($LASTEXITCODE -ne 0) { throw 'Nexus publish failed.' }
    dotnet publish 'utils/Nexus.UpdateWorker/Nexus.UpdateWorker.csproj' -c Release -r win-x64 --self-contained $runtimeMode -o (Join-Path $destination 'update')
    if ($LASTEXITCODE -ne 0) { throw 'Nexus update helper publish failed.' }
    & (Join-Path $PSScriptRoot 'Copy-NexusRuntimeNotices.ps1') -PublishRoot $destination
    Copy-Item 'COPYING', 'LICENSE.txt', 'NOTICE.txt', 'README.NEXUS.md', 'NEXUS-NOTICE.md', 'VALIDATION.NEXUS.md', 'CONTROLLER-SUPPORT.NEXUS.md' $destination
    $manifest = Join-Path $destination '.ds4windows-managed-files.txt'
    Get-ChildItem -LiteralPath $destination -File -Recurse -Force |
        Where-Object { $_.FullName -ne $manifest } |
        ForEach-Object { [IO.Path]::GetRelativePath($destination, $_.FullName).Replace('\','/') } |
        Sort-Object | Set-Content -LiteralPath $manifest -Encoding utf8
    if ($Test) {
        dotnet test 'Nexus.StartupChecks/Nexus.StartupChecks.csproj' -c Release
        if ($LASTEXITCODE -ne 0) { throw 'Nexus persistence tests failed.' }
        dotnet test 'DS4WindowsTests/DS4WindowsTests.csproj' -c Release -p:Platform=x64 --filter 'FullyQualifiedName~NexusPreviewIsolationTests|FullyQualifiedName~NexusFirstRunPersistenceTests|FullyQualifiedName~NexusWelcomePreferencesTests|FullyQualifiedName~NexusProfileHistoryTests|FullyQualifiedName~NexusDiagnosticsTests|FullyQualifiedName~NexusGuidedWorkflowTests|FullyQualifiedName~NexusControllerConnectionTests|FullyQualifiedName~NexusSearchAndDeviceDiagnosticTests|FullyQualifiedName~ControllerUiCapabilityPolicyTests'
        if ($LASTEXITCODE -ne 0) { throw 'Nexus isolation tests failed.' }
    }
    Write-Host "Nexus preview: $destination/DS4Windows.exe"
} finally {
    Pop-Location
}
