param(
  [Parameter(Mandatory=$true)][string]$Year,
  [Parameter(Mandatory=$true)][string]$DllFullPath,
  [Parameter(Mandatory=$true)][string]$AddinFullPath
)
$ErrorActionPreference = 'Stop'
$dir = Split-Path -Parent $AddinFullPath
if (!(Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
$xml = @"
<?xml version="1.0" encoding="utf-8"?>
<RevitAddIns>
  <AddIn Type="Command">
    <Name>Solo · Family Renamer</Name>
    <Assembly>$DllFullPath</Assembly>
    <AddInId>27782E0C-B734-4229-993E-9109DC41B9E6</AddInId>
    <FullClassName>RevitAPI_FamilyRenamerV02.R22.Main</FullClassName>
    <VendorId>ZIM</VendorId>
    <VendorDescription>Zimovets Revit Plugins</VendorDescription>
    <Text>Solo · Family Renamer</Text>
  </AddIn>
</RevitAddIns>
"@
Set-Content -Path $AddinFullPath -Value $xml -Encoding UTF8
Write-Host "Wrote $AddinFullPath"
