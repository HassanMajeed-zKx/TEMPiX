param([switch]$LiveReadOnly)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$env:DOTNET_CLI_HOME = Join-Path $PSScriptRoot '.buildhome'
$env:NUGET_PACKAGES = Join-Path $PSScriptRoot '.buildhome\packages'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$work = Join-Path $PSScriptRoot '.buildhome\verification'
$isolated = Join-Path $work 'isolated'
New-Item -ItemType Directory -Path $work,$isolated -Force | Out-Null
$manifest = Join-Path $work 'asInvoker.manifest'
$text = (Get-Content -LiteralPath app.manifest -Raw).Replace('requireAdministrator', 'asInvoker')
[IO.File]::WriteAllText($manifest, $text)
dotnet build ResNetConnect.csproj -c Release -p:VerificationBuild=true "-p:ApplicationManifest=$manifest" "-p:IntermediateOutputPath=$work\obj\" "-p:OutputPath=$work\build\" --source https://api.nuget.org/v3/index.json
if ($LASTEXITCODE -ne 0) { throw 'Verification build failed.' }
$exe = Join-Path $isolated 'ResNetConnect.exe'
Copy-Item -LiteralPath (Join-Path $work 'build\ResNetConnect.exe') -Destination $exe -Force
if (@(Get-ChildItem -LiteralPath $isolated -Force).Count -ne 1) { throw 'The verification EXE must be isolated from sidecar files.' }

$checks = @('--verify','--verify-engine','--verify-optimization','--verify-restoration','--verify-recovery',
    '--verify-speed','--verify-https','--verify-lifecycle','--verify-close-processes','--verify-release')
if ($LiveReadOnly) { $checks += @('--verify-adapter-readonly','--verify-gateways','--verify-https-live','--verify-speed-live','--verify-shell','--benchmark-optimized') }
foreach ($check in $checks) {
    $timing = [Diagnostics.Stopwatch]::StartNew()
    $output = & $exe $check | Out-String
    $code = $LASTEXITCODE
    Write-Output $output
    if ($code -ne 0) { throw "$check failed with exit code $code." }
    Write-Output ('{0}: {1} checks in {2:F0} ms' -f $check, ([regex]::Matches($output, '(?m)^PASS:')).Count, $timing.Elapsed.TotalMilliseconds)
}
& (Join-Path $PSScriptRoot 'Scripts\VerifyAdapterScript.ps1')
