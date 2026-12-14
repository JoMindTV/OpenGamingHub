param(
    [Parameter(Mandatory=$true)][string]$PublishRoot,
    [Parameter(Mandatory=$true)][string]$CertificateThumbprint,
    [Parameter(Mandatory=$true)][string]$TimestampUrl,
    [string]$SignTool = 'signtool.exe',
    [string]$ZipOutput
)
$ErrorActionPreference = 'Stop'
if (-not (Get-Command $SignTool -ErrorAction SilentlyContinue)) { throw 'Install the Windows SDK SignTool or pass its full path.' }
if ($TimestampUrl -notmatch '^https?://') { throw 'Use your certificate provider’s RFC 3161 timestamp URL.' }
$thumbprint = $CertificateThumbprint.Replace(' ', '')
if ($thumbprint -notmatch '^[0-9A-Fa-f]{40}$') { throw 'Supply the certificate’s SHA-1 thumbprint from the Windows certificate store.' }
$files = @('DS4Windows.exe', 'DS4Windows.dll', 'Nexus.Viiper.dll', 'update/Nexus.UpdateWorker.exe', 'update/Nexus.UpdateWorker.dll')
foreach ($relative in $files) {
    $path = Join-Path $PublishRoot $relative
    if (-not (Test-Path -LiteralPath $path)) { throw "Missing signing input: $relative" }
    & $SignTool sign /sha1 $thumbprint /fd SHA256 /tr $TimestampUrl /td SHA256 /d 'DS4Windows Nexus' $path
    if ($LASTEXITCODE -ne 0) { throw "Signing failed: $relative" }
    & $SignTool verify /pa /all /v $path
    if ($LASTEXITCODE -ne 0) { throw "Signature verification failed: $relative" }
}
$PublishRoot = (Resolve-Path -LiteralPath $PublishRoot).Path
$manifest = Join-Path $PublishRoot '.ds4windows-managed-files.txt'
Get-ChildItem -LiteralPath $PublishRoot -File -Recurse -Force |
    Where-Object { $_.FullName -ne $manifest } |
    ForEach-Object { $_.FullName.Substring((Resolve-Path $PublishRoot).Path.TrimEnd('\').Length + 1).Replace('\','/') } |
    Sort-Object | Set-Content -LiteralPath $manifest -Encoding utf8
$validationPath = Join-Path $PublishRoot 'VALIDATION.json'
if (Test-Path -LiteralPath $validationPath) {
    $validation = Get-Content -LiteralPath $validationPath -Raw | ConvertFrom-Json
    $validation.authenticode = 'signed-and-verified'
    $validation | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $validationPath -Encoding utf8
}
if ($ZipOutput) {
    $root = (Resolve-Path -LiteralPath $PublishRoot).Path
    if ((Split-Path $root -Leaf) -ne 'DS4Windows Nexus x64') { throw 'Use DS4Windows Nexus x64 as the package folder name.' }
    if (Test-Path -LiteralPath $ZipOutput) { throw 'Choose a new ZIP output path to preserve the previous package.' }
    Compress-Archive -LiteralPath $root -DestinationPath $ZipOutput -CompressionLevel Optimal
    $hash = (Get-FileHash -LiteralPath $ZipOutput -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $(Split-Path $ZipOutput -Leaf)" | Set-Content -LiteralPath "$ZipOutput.sha256" -Encoding ascii
}
Write-Host 'Nexus signatures verified. File manifest and requested ZIP/checksum are ready.' 
# This script uses a certificate already backed by your token/provider and available
# in the Windows certificate store. Cloud providers may require their own signing CLI.
# Never sign third-party drivers or libraries as if EmuCores authored them.
