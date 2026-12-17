param([Parameter(Mandatory)][ValidateSet('check','deploy','code','verify')][string]$Mode)
$ErrorActionPreference = 'Stop'
$subscription = '47e301cb-dc90-4895-bf1f-fb468d5be73f'
$group = 'rg-khaojai-pilot'
$template = Join-Path $PSScriptRoot 'main.bicep'
$work = Join-Path $PSScriptRoot "../obj/azure/$([guid]::NewGuid())"
New-Item -ItemType Directory -Path $work -Force | Out-Null
Write-Host "Deployment logs in $work"

function Invoke-PilotCommand([string]$step,[string]$exe,[string[]]$arguments) {
    $log = Join-Path $work "$step.log"
    & $exe @arguments *> $log
    $code = $LASTEXITCODE
    Add-Content (Join-Path $work 'status.log') "$step $code"
    if ($code -ne 0) {
        [Console]::Error.WriteLine("$step failed. See $log")
        exit $code
    }
}
function Invoke-PilotAzure([string]$step,[string[]]$arguments) {
    Invoke-PilotCommand $step az ($arguments + @('--subscription',$subscription,'--only-show-errors','-o','tsv'))
    (Get-Content (Join-Path $work "$step.log") -Raw)?.Trim()
}

$account = Invoke-PilotAzure account @('account','show','--query','name')
if ($account -cne 'KhaoJai') { throw 'Unexpected Azure subscription.' }
$target = Invoke-PilotAzure group @('group','show','-n',$group,'--query','location')
if ($target -ne 'southeastasia') { throw 'Unexpected resource group location.' }
$deployment = @('-g',$group,'--template-file',$template)
$active = $false
if ($env:KHAOJAI_APPROVAL_FILE -and $Mode -in 'check','deploy') {
    $devices = Get-Content -LiteralPath $env:KHAOJAI_APPROVAL_FILE -Raw | ConvertFrom-Json -AsHashtable
    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    if ($devices.Count -lt 1 -or $devices.Count -gt 20) { throw 'Invalid approval count' }
    foreach ($entry in $devices.GetEnumerator()) {
        if ($entry.Key -cnotmatch '^[A-F0-9]{32}$' -or $entry.Value -isnot [long] -or
            $entry.Value -le $now -or $entry.Value -gt ($now + 31 * 86400)) { throw 'Invalid fingerprint or expiry' }
    }
    $params = Join-Path $work 'approved.json'
    @{ parameters = @{ approvedDevices = @{ value = $devices } } } | ConvertTo-Json -Depth 5 | Set-Content $params
    $deployment += @('--parameters',"@$params")
    $active = $true
}
if ($Mode -in 'check','deploy') {
    Invoke-PilotAzure validate (@('deployment','group','validate') + $deployment + @('--query','properties.provisioningState'))
}
if ($Mode -ne 'verify') {
    $publish = Join-Path $work 'publish'
    $zip = Join-Path $work 'api.zip'
    Invoke-PilotCommand package dotnet @('publish',"$PSScriptRoot/../../KhaoJai.Api/KhaoJai.Api.csproj",'-c','Release','-o',$publish)
    if ((Get-ChildItem $publish -Recurse -Force -Filter local.settings.json) -or !(Test-Path "$publish/host.json")) {
        throw 'Unexpected Functions package contents.'
    }
    [IO.Compression.ZipFile]::CreateFromDirectory($publish,$zip)
}
if ($Mode -eq 'check') { return }
if ($Mode -eq 'deploy') {
    Invoke-PilotAzure provision (@('deployment','group','create','-n','khaojai-pilot') + $deployment + @('--query','properties.provisioningState'))
}
$app = Invoke-PilotAzure app @('deployment','group','show','-g',$group,'-n','khaojai-pilot','--query','properties.outputs.apiName.value')
if ($app -notmatch '^khaojai-api-[a-z0-9]{13}$') { throw 'Missing or unexpected deployment output.' }
$site = "https://management.azure.com/subscriptions/$subscription/resourceGroups/$group/providers/Microsoft.Web/sites/$app"
$hostName = Invoke-PilotAzure hostname @('rest','--method','get','--url',"${site}?api-version=2024-04-01",'--query','properties.defaultHostName')
if ($hostName -notlike "$app*.azurewebsites.net") { throw 'Unexpected API host.' }
if ($Mode -ne 'verify') {
    Invoke-PilotAzure upload @('functionapp','deployment','source','config-zip','-g',$group,'-n',$app,'--src',$zip,'--build-remote','false','--query','status')
}
for ($attempt=1; $attempt -le 18; $attempt++) {
    try {
        $result = Invoke-RestMethod "https://$hostName/api/health" -TimeoutSec 15 -MaximumRedirection 0
        if ($result.status -eq 'healthy') { break }
    } catch { if ($attempt -eq 18) { throw } }
    Start-Sleep 5
}
if ($result.status -ne 'healthy') { throw 'Health check did not return healthy.' }
foreach ($route in 'lessons','sentence','speech','audio','assess','usage') {
    $response = Invoke-WebRequest "https://$hostName/api/v1/$route" -Method Post -Body '{}' -ContentType 'application/json' -SkipHttpErrorCheck -TimeoutSec 30 -MaximumRedirection 0
    if ($response.StatusCode -notin 401,503 -or $response.Headers['X-KhaoJai-Policy'] -notcontains 'signed-v1') {
        throw "Unexpected $route guard response. Got HTTP $($response.StatusCode)."
    }
    if ($Mode -eq 'deploy' -and ($response.StatusCode -eq 401) -ne $active) { throw 'Unexpected activation state.' }
    Write-Host "$route protected. HTTP $($response.StatusCode)"
}
