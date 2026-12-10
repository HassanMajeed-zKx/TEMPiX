param([ValidateSet('Standalone','Both','Small')][string]$Release = 'Standalone')
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$env:DOTNET_CLI_HOME = Join-Path $PSScriptRoot '.buildhome'
$env:APPDATA = Join-Path $PSScriptRoot '.buildhome\AppData'
$env:NUGET_PACKAGES = Join-Path $PSScriptRoot '.buildhome\packages'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'

# All release aliases now produce the same compact, single-EXE Windows build.
# Runtime libraries are embedded by the project; Windows supplies Framework 4.8.
dotnet build ResNetConnect.csproj -c Release -p:ApplicationManifest=app.manifest -p:IntermediateOutputPath=.buildhome\release-obj\ -p:OutputPath=.buildhome\release-build\ -p:DebugType=None -p:DebugSymbols=false --source https://api.nuget.org/v3/index.json
if ($LASTEXITCODE -ne 0) { throw 'Release build failed.' }
$built = Join-Path $PSScriptRoot '.buildhome\release-build\ResNetConnect.exe'
$bytes = [IO.File]::ReadAllBytes($built)
if ($bytes.LongLength -gt 10000000) { throw 'Release exceeds the hard 10,000,000-byte size limit; no final EXE was copied.' }
if (-not [Text.Encoding]::UTF8.GetString($bytes).Contains('level="requireAdministrator"')) {
    throw 'Release administrator manifest is missing; no final EXE was copied.'
}
New-Item -ItemType Directory -Force artifacts\standalone,artifacts\small | Out-Null
foreach ($destination in @('TEMPiX.exe','ResNetConnect.exe','artifacts\standalone\TEMPiX.exe','artifacts\standalone\ResNetConnect.exe','artifacts\small\ResNetConnect.exe')) {
    # Stage on the same volume so an interrupted copy cannot truncate a working EXE.
    $target = Join-Path $PSScriptRoot $destination
    $stage = Join-Path (Split-Path $built) ([IO.Path]::GetRandomFileName())
    try {
        [IO.File]::WriteAllBytes($stage, $bytes)
        if ([IO.File]::Exists($target)) {
            [IO.File]::Replace($stage, $target, "$stage.bak")
            [IO.File]::Delete("$stage.bak")
        } else { [IO.File]::Move($stage, $target) }
    } finally { [IO.File]::Delete($stage) }
}
Get-Item -LiteralPath TEMPiX.exe | Select-Object FullName,Length
