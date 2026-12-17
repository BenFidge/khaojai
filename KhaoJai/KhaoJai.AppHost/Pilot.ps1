#requires -Version 7.2
param([ValidateSet('check','verify','deploy','code')][string]$Mode = 'check')
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'KhaoJai.AppHost.csproj'
$version = ([xml](Get-Content $project -Raw)).Project.Sdk.Split('/')[1]
$packages = $env:NUGET_PACKAGES ?? (Join-Path $HOME '.nuget/packages')
$cli = Join-Path $packages "aspire.cli.win-x64/$version/tools/net10.0/win-x64/aspire.exe"
if (!(Test-Path $cli)) {
    dotnet restore $project
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
}
& $cli do "pilot-$Mode" --project $project --non-interactive
exit $LASTEXITCODE
