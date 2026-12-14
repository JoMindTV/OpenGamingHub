[CmdletBinding()]
param([Parameter(Mandatory)][string]$Msi,[switch]$DisposableMachine)
$ErrorActionPreference='Stop'
if(-not $DisposableMachine){throw 'Run only on a disposable Windows test machine; pass -DisposableMachine explicitly.'}
$Msi=[IO.Path]::GetFullPath($Msi)
$installer=New-Object -ComObject WindowsInstaller.Installer
$database=$installer.OpenDatabase($Msi,0)
function Property([string]$Name){$sql='SELECT `Value` FROM `Property` WHERE `Property`=''{0}''' -f $Name;$view=$database.OpenView($sql);$view.Execute();$record=$view.Fetch();return $record.StringData(1)}
if((Property 'ProductName') -ne 'DS4Windows Nexus' -or (Property 'Manufacturer') -ne 'EmuCores' -or (Property 'UpgradeCode') -ne '{6048DD86-88D7-47EA-B96E-6D235561974B}') {throw 'Refusing to install/uninstall a package without the Nexus identity.'}
$product=Property 'ProductCode'
$install=Join-Path $env:TEMP ('Nexus-Install-Test-'+[Guid]::NewGuid().ToString('N'))
$config=Join-Path $env:APPDATA 'DS4WindowsNexus'
New-Item -ItemType Directory -Path $config -Force | Out-Null
$sentinel=Join-Path $config ('installer-test-'+[Guid]::NewGuid().ToString('N')+'.txt')
[IO.File]::WriteAllText($sentinel,'Settings must survive install and uninstall.')
function Msi-Run([string[]]$Arguments){$p=Start-Process msiexec.exe -ArgumentList $Arguments -PassThru -Wait;if($p.ExitCode -notin 0,3010){throw "Windows Installer failed with exit code $($p.ExitCode)."}}
try{
  Msi-Run -Arguments @('/i',"`"$Msi`"",'/qn','/norestart',"INSTALLFOLDER=`"$install`"",'/l*v',"`"$install-install.log`"")
  if(-not (Test-Path (Join-Path $install 'DS4Windows.exe'))){throw 'Application executable was not installed.'}
  if((Get-Content -Raw $sentinel) -ne 'Settings must survive install and uninstall.'){throw 'Configuration sentinel was changed.'}
  Msi-Run -Arguments @('/x',$product,'/qn','/norestart','/l*v',"`"$install-uninstall.log`"")
  if(Test-Path (Join-Path $install 'DS4Windows.exe')){throw 'Executable remained after uninstall.'}
  if(-not (Test-Path $sentinel)){throw 'Uninstall removed user settings.'}
  Write-Host 'Clean install/uninstall checks passed. No controller or driver operation was exercised.'
}
finally{
  if(Test-Path (Join-Path $install 'DS4Windows.exe')){Start-Process msiexec.exe -ArgumentList @('/x',$product,'/qn','/norestart') -Wait | Out-Null}
  Remove-Item -LiteralPath $sentinel -ErrorAction SilentlyContinue
}
