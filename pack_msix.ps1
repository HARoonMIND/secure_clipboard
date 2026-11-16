# Builds SecureClipboard.msix ready for Store upload.
# Prereq: fill in the 3 identity placeholders in Package.appxmanifest.
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$payload = Join-Path $root "msixpub"
$makeappx = "C:\Program Files (x86)\Windows Kits\10\bin\10.0.26100.0\x64\makeappx.exe"

# Block packaging while the Partner Center placeholders are still in place
$manifest = Get-Content (Join-Path $root "Package.appxmanifest") -Raw
if ($manifest -match "YOUR-PACKAGE-ID-NAME|YOUR-PUBLISHER-ID|YOUR-PUBLISHER-DISPLAY-NAME") {
    throw "Fill in the identity values from Partner Center in Package.appxmanifest first."
}

Write-Host "==> dotnet publish (self-contained)"
dotnet publish -c Release -r win-x64 --self-contained true -o $payload
if ($LASTEXITCODE -ne 0) { throw "publish failed" }

Copy-Item (Join-Path $root "Package.appxmanifest") (Join-Path $payload "AppxManifest.xml") -Force
Copy-Item (Join-Path $root "Images") (Join-Path $payload "Images") -Recurse -Force

# Drop symbols — the Store doesn't want .pdb in the package
Remove-Item (Join-Path $payload "*.pdb") -ErrorAction SilentlyContinue

Write-Host "==> makeappx pack"
& $makeappx pack /d $payload /p (Join-Path $root "SecureClipboard.msix") /o /v | Select-Object -Last 3
if ($LASTEXITCODE -ne 0) { throw "makeappx failed" }

Remove-Item $payload -Recurse -Force
Write-Host "==> done: $root\SecureClipboard.msix"
