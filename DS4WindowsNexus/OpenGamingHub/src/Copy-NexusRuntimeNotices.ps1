param([Parameter(Mandatory=$true)][string]$PublishRoot)
$ErrorActionPreference='Stop'
$config=Get-Content -Raw (Join-Path $PublishRoot 'DS4Windows.runtimeconfig.json') | ConvertFrom-Json
if(-not $config.runtimeOptions.includedFrameworks){return} # Explicit framework-dependent developer builds.
$location=(& dotnet nuget locals global-packages --list)
if($LASTEXITCODE -ne 0){throw 'Could not locate the runtime package notices.'}
$packageRoot=($location -split ': ',2)[1].Trim()
foreach($framework in $config.runtimeOptions.includedFrameworks){
  $package=($framework.name+'.Runtime.win-x64').ToLowerInvariant()
  $folder=Join-Path (Join-Path $packageRoot $package) $framework.version
  $destination=Join-Path (Join-Path (Join-Path $PublishRoot 'notices/dotnet') $framework.name) $framework.version
  $notices=@(Get-ChildItem -LiteralPath $folder -File | Where-Object {$_.Name -match '^(LICENSE|THIRD.PARTY.NOTICES)(\..*)?$'})
  if(-not $notices){throw "Missing runtime redistribution notices: $package $($framework.version)"}
  New-Item -ItemType Directory -Force -Path $destination | Out-Null
  foreach($notice in $notices){Copy-Item -LiteralPath $notice.FullName -Destination $destination -Force}
}
