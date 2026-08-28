# Tests Master Data MVC pages against running API + MVC (localhost:5272 / 5290)
$ErrorActionPreference = 'Stop'
$mvcBase = 'http://localhost:5290'
$loginEmail = 'superadmin@pharmacy.local'
$loginPassword = 'SuperAdmin@123'

function Get-AntiForgery {
    param([string]$Html)
    if ($Html -match 'name="__RequestVerificationToken"\s+type="hidden"\s+value="([^"]+)"') { return $Matches[1] }
    if ($Html -match 'value="([^"]+)"\s+name="__RequestVerificationToken"') { return $Matches[1] }
    throw 'Anti-forgery token not found'
}

function Invoke-Mvc {
    param(
        [Microsoft.PowerShell.Commands.WebRequestSession]$Session,
        [string]$Method = 'GET',
        [string]$Url,
        [hashtable]$Form = $null,
        [switch]$AllowRedirect
    )
    $params = @{
        Uri             = $Url
        WebSession      = $Session
        UseBasicParsing = $true
        Method          = $Method
        ErrorAction     = 'Stop'
    }
    if ($Form) { $params['Body'] = $Form }
    if ($AllowRedirect) { $params['MaximumRedirection'] = 10 }
    else { $params['MaximumRedirection'] = 0 }
    try {
        return Invoke-WebRequest @params
    }
    catch {
        $resp = $null
        if ($_.Exception.Response) { $resp = $_.Exception.Response }
        elseif ($_.Exception.InnerException -and $_.Exception.InnerException.Response) {
            $resp = $_.Exception.InnerException.Response
        }
        if ($resp -and -not $AllowRedirect) {
            $status = [int]$resp.StatusCode
            $location = $resp.Headers['Location']
            return [PSCustomObject]@{
                StatusCode = $status
                Headers    = @{ Location = $location }
                Content    = ''
            }
        }
        throw
    }
}

$session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
Write-Host '=== Login ===' -ForegroundColor Cyan
$loginPage = Invoke-Mvc -Session $session -Url "$mvcBase/Account/Login"
$token = Get-AntiForgery -Html $loginPage.Content
$loginResp = Invoke-Mvc -Session $session -Method POST -Url "$mvcBase/Account/Login" -Form @{
    '__RequestVerificationToken' = $token
    Email                        = $loginEmail
    Password                     = $loginPassword
    ReturnUrl                    = '/Categories'
} -AllowRedirect
if ($loginResp.StatusCode -notin 200, 302) { throw "Login failed: $($loginResp.StatusCode)" }
Write-Host 'Login OK' -ForegroundColor Green

function Test-Module {
    param(
        [string]$Name,
        [string]$BasePath,
        [hashtable]$CreateFields,
        [hashtable]$EditFields,
        [string]$SearchField = 'Name'
    )
    Write-Host "`n=== $Name ===" -ForegroundColor Cyan
    $suffix = [guid]::NewGuid().ToString('N').Substring(0, 8)

    # Index
    $index = Invoke-Mvc -Session $session -Url "$mvcBase/$BasePath" -AllowRedirect
    if ($index.StatusCode -ne 200) { throw "$Name Index failed: $($index.StatusCode)" }
    Write-Host "  Index OK"

    # Create form
    $createPage = Invoke-Mvc -Session $session -Url "$mvcBase/$BasePath/Create" -AllowRedirect
    if ($createPage.StatusCode -ne 200) { throw "$Name Create GET failed: $($createPage.StatusCode)" }
    $token = Get-AntiForgery -Html $createPage.Content
    $form = @{ '__RequestVerificationToken' = $token }
    foreach ($k in $CreateFields.Keys) { $form[$k] = $CreateFields[$k] -replace '\{suffix\}', $suffix }
    $createResp = Invoke-Mvc -Session $session -Method POST -Url "$mvcBase/$BasePath/Create" -Form $form
    if ($createResp.StatusCode -ne 302) { throw "$Name Create POST failed: $($createResp.StatusCode)" }
    $detailsUrl = $createResp.Headers['Location']
    Write-Host "  Create OK -> $detailsUrl"

    # Details
    $details = Invoke-Mvc -Session $session -Url "$mvcBase$detailsUrl" -AllowRedirect
    if ($details.StatusCode -ne 200) { throw "$Name Details failed: $($details.StatusCode)" }
    if ($details.Content -notmatch $suffix) { throw "$Name Details missing created entity" }
    Write-Host "  Details OK"

    # Extract id from URL
    if ($detailsUrl -notmatch '/([0-9a-f-]{36})$') { throw "Could not parse id from $detailsUrl" }
    $id = $Matches[1]

    # Search
    $searchTerm = $CreateFields.Values | Where-Object { $_ -match '\{suffix\}' } | ForEach-Object { $_ -replace '\{suffix\}', $suffix } | Select-Object -First 1
    if ($searchTerm) {
        $search = Invoke-Mvc -Session $session -Url "$mvcBase/$BasePath?search=$searchTerm&page=1&pageSize=10" -AllowRedirect
        if ($search.StatusCode -ne 200 -or $search.Content -notmatch $suffix) { throw "$Name Search failed" }
        Write-Host "  Search OK"
    }

    # Edit
    $editPage = Invoke-Mvc -Session $session -Url "$mvcBase/$BasePath/Edit/$id" -AllowRedirect
    if ($editPage.StatusCode -ne 200) { throw "$Name Edit GET failed" }
    $token = Get-AntiForgery -Html $editPage.Content
    $editForm = @{ '__RequestVerificationToken' = $token; Id = $id }
    foreach ($k in $EditFields.Keys) { $editForm[$k] = $EditFields[$k] -replace '\{suffix\}', $suffix }
    $editResp = Invoke-Mvc -Session $session -Method POST -Url "$mvcBase/$BasePath/Edit/$id" -Form $editForm
    if ($editResp.StatusCode -ne 302) { throw "$Name Edit POST failed: $($editResp.StatusCode)" }
    Write-Host "  Edit OK"

    # Toggle deactivate
    $details2 = Invoke-Mvc -Session $session -Url "$mvcBase/$BasePath/Details/$id" -AllowRedirect
    $token = Get-AntiForgery -Html $details2.Content
    $toggleResp = Invoke-Mvc -Session $session -Method POST -Url "$mvcBase/$BasePath/ToggleActive/$id" -Form @{ '__RequestVerificationToken' = $token }
    if ($toggleResp.StatusCode -ne 302) { throw "$Name ToggleActive failed" }
    Write-Host "  ToggleActive OK"

    # Soft delete
    $details3 = Invoke-Mvc -Session $session -Url "$mvcBase/$BasePath/Details/$id" -AllowRedirect
    $token = Get-AntiForgery -Html $details3.Content
    $deleteResp = Invoke-Mvc -Session $session -Method POST -Url "$mvcBase/$BasePath/Delete/$id" -Form @{ '__RequestVerificationToken' = $token }
    if ($deleteResp.StatusCode -ne 302) { throw "$Name Delete failed" }
    Write-Host "  Delete OK"
}

Test-Module -Name 'Categories' -BasePath 'Categories' `
    -CreateFields @{ Name = 'Cat {suffix}'; Description = 'Test'; IsActive = 'true' } `
    -EditFields @{ Name = 'Cat Upd {suffix}'; Description = 'Updated'; IsActive = 'true' }

Test-Module -Name 'Companies' -BasePath 'Companies' `
    -CreateFields @{ Name = 'Co {suffix}'; Phone = '03001234567'; Email = 'co{suffix}@test.local'; Address = '123 St'; IsActive = 'true' } `
    -EditFields @{ Name = 'Co Upd {suffix}'; Phone = '03009999999'; Email = 'co{suffix}@test.local'; Address = '456 Ave'; IsActive = 'true' }

Test-Module -Name 'Suppliers' -BasePath 'Suppliers' `
    -CreateFields @{ Name = 'Sup {suffix}'; Phone = '03001111111'; Email = 'sup{suffix}@test.local'; Address = 'Sup St'; IsActive = 'true' } `
    -EditFields @{ Name = 'Sup Upd {suffix}'; Phone = '03002222222'; Email = 'sup{suffix}@test.local'; Address = 'Sup Ave'; IsActive = 'true' }

Test-Module -Name 'Customers' -BasePath 'Customers' `
    -CreateFields @{ Name = 'Cust {suffix}'; Phone = '03003333333'; Email = 'cust{suffix}@test.local'; Address = 'Cust St'; IsActive = 'true' } `
    -EditFields @{ Name = 'Cust Upd {suffix}'; Phone = '03004444444'; Email = 'cust{suffix}@test.local'; Address = 'Cust Ave'; IsActive = 'true' }

Write-Host "`nAll Master Data MVC CRUD tests passed!" -ForegroundColor Green
