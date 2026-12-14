# Signing DS4Windows Nexus v1

The supplied executables are not signed yet. Signing requires an issued code-signing
certificate backed by your hardware token/provider or an approved cloud signing service.
No private key or certificate has been generated or embedded in this project.

## Windows certificate-store / token route

Install your certificate provider's tools and Windows SDK SignTool. Extract the app
into `DS4Windows Nexus x64`, then run PowerShell from the package's parent folder:

Use this invocation with your issued values:

```powershell
New-Item -ItemType Directory -Force '.\signed' | Out-Null
& '.\DS4Windows Nexus x64\Sign-Nexus.ps1' `
  -PublishRoot '.\DS4Windows Nexus x64' `
  -CertificateThumbprint '<YOUR CERTIFICATE THUMBPRINT>' `
  -TimestampUrl '<YOUR PROVIDER RFC3161 TIMESTAMP URL>' `
  -SignTool '<PATH TO signtool.exe>' `
  -ZipOutput '.\signed\DS4Windows-Nexus-x64.zip'
```

The script signs the Nexus executable, first-party assemblies and update helper,
uses SHA-256 and timestamping, verifies each signature with the Authenticode policy,
then rebuilds the managed-file manifest and optional ZIP/checksum. It does not sign
Microsoft's runtime installer or third-party DLLs as EmuCores code. Preserve their
original signatures and notices. A signing service may require its own CLI instead
of a certificate thumbprint; the executable set and verification order stay the same.

Rebuild BOTH public ZIPs from the signed app folder before uploading a release.
The first-run bundle must contain those same signed application bytes, plus the
unchanged verified Microsoft runtime installer and first-run launcher. Do not sign
files after generating the final archive hashes.

## GitHub release convention

Publish stable tags such as `v1.0.0`, `v1.0.1` with the main asset named exactly
`DS4Windows-Nexus-x64.zip`. Publish the optional bundle as
`DS4Windows-Nexus-x64-First-Run.zip`, plus matching source and SHA256SUMS.txt.
The in-app checker ignores prereleases and other repositories; it requires GitHub's
SHA-256 digest for the small app asset and verifies the actual download. It does
not install or execute downloads automatically. Signed in-place installation uses
a separate embedded release-package public key, not the Authenticode certificate.

Microsoft reference: https://learn.microsoft.com/en-us/windows/win32/seccrypto/signtool
Open-source signing application: https://signpath.org/
