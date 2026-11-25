# Builds Cardinal.msi from a published window (with cardinald.exe in it), on
# Windows with WiX 5 (dotnet tool install --global wix --version 5.0.2):
#   build.ps1 -Publish <folder> -Version 0.1.19 [-Out Cardinal.msi]
param([Parameter(Mandatory)][string]$Publish, [Parameter(Mandatory)][string]$Version, [string]$Out = "Cardinal.msi")
$ErrorActionPreference = "Stop"
if (-not (Test-Path (Join-Path $Publish "cardinald.exe"))) { throw "no cardinald.exe in $Publish" }
foreach ($ext in "Firewall", "UI", "Util") {
    & wix extension add -g "WixToolset.$ext.wixext/5.0.2" | Out-Null
}
& wix build (Join-Path $PSScriptRoot "Cardinal.wxs") -ext WixToolset.Firewall.wixext `
    -ext WixToolset.UI.wixext -ext WixToolset.Util.wixext `
    -arch x64 -d "Publish=$Publish" -d "Version=$Version" -o $Out
if ($LASTEXITCODE -ne 0) { throw "wix build failed" }
Get-Item $Out | Select-Object Name, Length
