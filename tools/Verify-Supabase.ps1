param([string]$TestIdentityPath)
$ErrorActionPreference='Stop'
$base='https://pkstbcehcvblposryejg.supabase.co'
$key='sb_publishable_GntIPDoYYLI69DID_GrNSg_yZm1Cw0k'
$headers=@{apikey=$key}
function Request([string]$route,[int]$expected,[string]$method='GET',$body=$null,$bearer=$null) {
    $h=@{apikey=$key};if($bearer){$h.Authorization="Bearer $bearer"}
    $args=@{Uri=$base+$route;Method=$method;Headers=$h;SkipHttpErrorCheck=$true;TimeoutSec=35}
    if($null -ne $body){$args.Body=ConvertTo-Json $body -Compress;$args.ContentType='application/json'}
    $r=Invoke-WebRequest @args
    if([int]$r.StatusCode -ne $expected){throw "$method $route returned $($r.StatusCode), expected $expected. $($r.Content)"}
    "PASS: $method $route -> $expected" | Write-Host
    if($r.Content){return ($r.Content|ConvertFrom-Json)}
}
$config=Request '/functions/v1/bhusurvey-api/api/config' 200
if($config.name -ne 'BhuSurvey'){throw 'Wrong service identity'}
$null=Request '/functions/v1/bhusurvey-api/api/catalogue' 200
$null=Request '/functions/v1/bhusurvey-api/api/me' 401
$null=Request '/rest/v1/bhusurvey_orders?select=id' 401
$null=Request '/rest/v1/bhusurvey_notices?select=id' 401
$null=Request '/rest/v1/rpc/bhusurvey_create_order' 401 'POST' @{p_user=[Guid]::Empty.ToString();p_product='';p_request=[Guid]::NewGuid().ToString();p_payments_ready=$true}
if($TestIdentityPath) {
    $identity=Get-Content -LiteralPath $TestIdentityPath -Raw | ConvertFrom-Json
    if($identity.email -notlike 'bhusurvey-qa-*@test.invalid'){throw 'Only isolated .invalid test identities may be used by this harness'}
    $session=Request '/auth/v1/token?grant_type=password' 200 'POST' @{email=$identity.email;password=$identity.password}
    $token=$session.access_token
    try {
        $account=Request '/functions/v1/bhusurvey-api/api/me' 200 'GET' $null $token
        if($account.email -ne $identity.email -or $account.resources.Count -ne 0 -or $account.orders.Count -ne 0){throw 'Unexpected account contents'}
        $null=Request '/functions/v1/bhusurvey-api/api/notifications' 200 'GET' $null $token
        $null=Request '/functions/v1/bhusurvey-api/api/orders/00000000000000000000000000000000/refresh' 404 'POST' @{} $token
        $null=Request '/functions/v1/bhusurvey-api/api/resources/00000000000000000000000000000000/download' 403 'GET' $null $token
        $session=Request '/auth/v1/token?grant_type=refresh_token' 200 'POST' @{refresh_token=$session.refresh_token}
        $token=$session.access_token
        $null=Request '/functions/v1/bhusurvey-api/api/me' 200 'GET' $null $token
        $null=Request '/functions/v1/bhusurvey-api/api/logout' 204 'POST' @{} $token
        $null=Request '/functions/v1/bhusurvey-api/api/me' 401 'GET' $null $token
        'PASS: real Auth login/refresh and immediate revocation through the deployed service.' | Write-Host
    } finally {
        # Also revoke on a failed assertion; deletion of the isolated identity is a separate operator cleanup.
        try {Invoke-WebRequest -Uri "$base/auth/v1/logout?scope=global" -Method Post -Headers @{apikey=$key;Authorization="Bearer $token"} -SkipHttpErrorCheck -TimeoutSec 20 | Out-Null}catch{}
    }
}
