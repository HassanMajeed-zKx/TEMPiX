$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$env:DOTNET_CLI_HOME = Join-Path $PSScriptRoot '.buildhome'
$env:APPDATA = Join-Path $PSScriptRoot '.buildhome\AppData'
$env:NUGET_PACKAGES = Join-Path $PSScriptRoot '.buildhome\packages'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
dotnet publish -c Release --self-contained false -p:PublishSingleFile=true -p:EnableSingleFileAnalyzer=false -p:NuGetAudit=false -o artifacts
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
Move-Item -LiteralPath (Join-Path $PSScriptRoot 'artifacts\ResNetConnect.exe') -Destination (Join-Path $PSScriptRoot 'ResNetConnect.exe') -Force
Get-Item (Join-Path $PSScriptRoot 'ResNetConnect.exe') | Select-Object Name, Length
