# Builds and signs SecureClipboard.msix for sideloading (GitHub releases).
# Creates a self-signed code-signing cert (CN=HARoonMIND) in the current user's
# store on first run, exports the public part as SecureClipboard.cer next to
# the .msix — users must trust that .cer once before installing.
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$payload = Join-Path $root "msixpub"
$msix = Join-Path $root "SecureClipboard.msix"
$cer = Join-Path $root "SecureClipboard.cer"
$publisher = "HARoonMIND"
$bin = "C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64"
$makeappx = Join-Path $bin "makeappx.exe"
$signtool = Join-Path $bin "signtool.exe"

Write-Host "==> dotnet publish (self-contained)"
dotnet publish -c Release -r win-x64 --self-contained true -o $payload
if ($LASTEXITCODE -ne 0) { throw "publish failed" }

Copy-Item (Join-Path $root "Package.sideload.appxmanifest") (Join-Path $payload "AppxManifest.xml") -Force
Copy-Item (Join-Path $root "Images") (Join-Path $payload "Images") -Recurse -Force
Remove-Item (Join-Path $payload "*.pdb") -ErrorAction SilentlyContinue

Write-Host "==> makeappx pack"
& $makeappx pack /d $payload /p $msix /o /v | Select-Object -Last 3
if ($LASTEXITCODE -ne 0) { throw "makeappx failed" }
Remove-Item $payload -Recurse -Force

Write-Host "==> signing certificate (CN=$publisher)"
$cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert |
    Where-Object Subject -eq "CN=$publisher" | Select-Object -First 1
if (-not $cert) {
    $cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject "CN=$publisher" `
        -CertStoreLocation Cert:\CurrentUser\My -FriendlyName "SecureClipboard sideload" `
        -NotAfter (Get-Date).AddYears(3)
    Write-Host "    created self-signed cert $($cert.Thumbprint)"
} else {
    Write-Host "    reusing cert $($cert.Thumbprint)"
}
Export-Certificate -Cert $cert -FilePath $cer -Force | Out-Null

Write-Host "==> signtool sign"
& $signtool sign /fd SHA256 /sha1 $cert.Thumbprint /s My /v $msix | Select-Object -Last 4
if ($LASTEXITCODE -ne 0) { throw "signtool failed" }

Write-Host "==> done:"
Write-Host "    $msix"
Write-Host "    $cer"
Write-Host ""
Write-Host "Install on a fresh machine (admin, once):"
Write-Host "    Import-Certificate -FilePath SecureClipboard.cer -CertStoreLocation Cert:\LocalMachine\TrustedPeople"
Write-Host "    Add-AppxPackage SecureClipboard.msix"
