# Master Data MVC CRUD smoke test via curl (requires API + MVC running)
$ErrorActionPreference = 'Stop'
$base = 'http://localhost:5290'
$cookie = Join-Path $PSScriptRoot 'mvc-cookies.txt'
if (Test-Path $cookie) { Remove-Item $cookie -Force }

function Get-TokenFromHtml([string]$Html) {
    if ($Html -match 'name="__RequestVerificationToken"\s+type="hidden"\s+value="([^"]+)"') { return $Matches[1] }
    if ($Html -match 'value="([^"]+)"\s+name="__RequestVerificationToken"') { return $Matches[1] }
    throw 'Anti-forgery token not found'
}

function Invoke-Page {
    param([string]$Url, [string]$OutFile, [switch]$Post, [hashtable]$Fields)
    $args = @('-s', '-c', $cookie, '-b', $cookie, '-w', "`nHTTP:%{http_code}`n", '-o', $OutFile)
    if ($Post) {
        $headerFile = "$OutFile.headers"
        $args = @('-s', '-D', $headerFile, '-c', $cookie, '-b', $cookie, '-w', "`nHTTP:%{http_code}`n", '-o', $OutFile)
        $args += @('-X', 'POST', '-H', 'Content-Type: application/x-www-form-urlencoded')
        foreach ($k in $Fields.Keys) { $args += @('--data-urlencode', "$k=$($Fields[$k])") }
        $args += $Url
    }
    else {
        $args += $Url
    }
    $output = & curl.exe @args 2>&1
    $code = [int]($output | Select-String 'HTTP:(\d+)' | ForEach-Object { $_.Matches[0].Groups[1].Value })
    $location = $null
    if ($Post) {
        $headerFile = "$OutFile.headers"
        if (Test-Path $headerFile) {
            $headerText = Get-Content $headerFile -Raw
            if ($headerText -match '(?im)^Location:\s*(.+)$') { $location = $Matches[1].Trim() }
            Remove-Item $headerFile -Force -ErrorAction SilentlyContinue
        }
    }
    return [PSCustomObject]@{ StatusCode = $code; Location = $location }
}

Write-Host '=== Login ===' -ForegroundColor Cyan
$loginFile = Join-Path $PSScriptRoot 'login-page.html'
Invoke-Page -Url "$base/Account/Login" -OutFile $loginFile | Out-Null
$token = Get-TokenFromHtml (Get-Content $loginFile -Raw)
$loginResult = Invoke-Page -Url "$base/Account/Login" -Post -OutFile (Join-Path $PSScriptRoot 'post-login.html') -Fields @{
    '__RequestVerificationToken' = $token
    Email                        = 'superadmin@pharmacy.local'
    Password                     = 'SuperAdmin@123'
    ReturnUrl                    = '/Categories'
}
if ($loginResult.StatusCode -notin 200, 302) { throw "Login failed: HTTP $($loginResult.StatusCode)" }
Write-Host 'Login OK' -ForegroundColor Green

function Test-Entity {
    param([string]$Name, [string]$Route, [hashtable]$Create, [hashtable]$Edit)
    Write-Host "`n=== $Name ===" -ForegroundColor Cyan
    $suffix = [guid]::NewGuid().ToString('N').Substring(0, 8)
    $tmp = Join-Path $PSScriptRoot "tmp-$Route"

    $indexResult = Invoke-Page -Url "$base/${Route}" -OutFile "$tmp-index.html"
    if ($indexResult.StatusCode -ne 200) { throw "$Name Index HTTP $($indexResult.StatusCode)" }
    Write-Host '  Index OK'

    $createGet = Invoke-Page -Url "$base/${Route}/Create" -OutFile "$tmp-create.html"
    if ($createGet.StatusCode -ne 200) { throw "$Name Create GET HTTP $($createGet.StatusCode)" }
    $token = Get-TokenFromHtml (Get-Content "$tmp-create.html" -Raw)
    $fields = @{ '__RequestVerificationToken' = $token }
    foreach ($k in $Create.Keys) { $fields[$k] = ($Create[$k] -replace '\{suffix\}', $suffix) }
    $createResult = Invoke-Page -Url "$base/${Route}/Create" -Post -OutFile "$tmp-create-post.html" -Fields $fields
    if ($createResult.StatusCode -notin 200, 302) { throw "$Name Create POST HTTP $($createResult.StatusCode)" }
    if (-not $createResult.Location) { throw "$Name Create POST missing Location header" }
    if ($createResult.Location -notmatch '/Details/([0-9a-f-]{36})') { throw "$Name could not parse Details id" }
    $id = $Matches[1]
    $detailsResult = Invoke-Page -Url "$base$($createResult.Location)" -OutFile "$tmp-created.html"
    if ($detailsResult.StatusCode -ne 200) { throw "$Name Details HTTP $($detailsResult.StatusCode)" }
    $detailsHtml = Get-Content "$tmp-created.html" -Raw
    if ($detailsHtml -notmatch $suffix) { throw "$Name Details missing entity" }
    Write-Host "  Create OK (id=$id)"

    $searchName = ($Create['Name'] -replace '\{suffix\}', $suffix)
    $searchUrl = "$base/${Route}?search=$([uri]::EscapeDataString($searchName))&page=1&pageSize=10"
    $searchResult = Invoke-Page -Url $searchUrl -OutFile "$tmp-search.html"
    if ($searchResult.StatusCode -ne 200 -or (Get-Content "$tmp-search.html" -Raw) -notmatch [regex]::Escape($searchName)) { throw "$Name Search failed" }
    Write-Host '  Search OK'

    $editGet = Invoke-Page -Url "$base/${Route}/Edit/$id" -OutFile "$tmp-edit.html"
    if ($editGet.StatusCode -ne 200) { throw "$Name Edit GET HTTP $($editGet.StatusCode)" }
    $token = Get-TokenFromHtml (Get-Content "$tmp-edit.html" -Raw)
    $editFields = @{ '__RequestVerificationToken' = $token; Id = $id }
    foreach ($k in $Edit.Keys) { $editFields[$k] = ($Edit[$k] -replace '\{suffix\}', $suffix) }
    $editResult = Invoke-Page -Url "$base/${Route}/Edit/$id" -Post -OutFile "$tmp-edit-post.html" -Fields $editFields
    if ($editResult.StatusCode -notin 200, 302) { throw "$Name Edit POST HTTP $($editResult.StatusCode)" }
    Write-Host '  Edit OK'

    $detailsPage = Invoke-Page -Url "$base/${Route}/Details/$id" -OutFile "$tmp-details.html"
    $token = Get-TokenFromHtml (Get-Content "$tmp-details.html" -Raw)
    $toggleResult = Invoke-Page -Url "$base/${Route}/ToggleActive/$id" -Post -OutFile "$tmp-toggle.html" -Fields @{ '__RequestVerificationToken' = $token }
    if ($toggleResult.StatusCode -notin 200, 302) { throw "$Name Toggle HTTP $($toggleResult.StatusCode)" }
    Write-Host '  ToggleActive OK'

    Invoke-Page -Url "$base/${Route}/Details/$id" -OutFile "$tmp-details2.html" | Out-Null
    $token = Get-TokenFromHtml (Get-Content "$tmp-details2.html" -Raw)
    $deleteResult = Invoke-Page -Url "$base/${Route}/Delete/$id" -Post -OutFile "$tmp-delete.html" -Fields @{ '__RequestVerificationToken' = $token }
    if ($deleteResult.StatusCode -notin 200, 302) { throw "$Name Delete HTTP $($deleteResult.StatusCode)" }
    Write-Host '  Delete OK'
}

Test-Entity -Name 'Categories' -Route 'Categories' -Create @{ Name='Cat {suffix}'; Description='Test'; IsActive='true' } -Edit @{ Name='Cat Upd {suffix}'; Description='Updated'; IsActive='true' }
Test-Entity -Name 'Companies' -Route 'Companies' -Create @{ Name='Co {suffix}'; Phone='03001234567'; Email='co{suffix}@test.local'; Address='123 St'; IsActive='true' } -Edit @{ Name='Co Upd {suffix}'; Phone='03009999999'; Email='co{suffix}@test.local'; Address='456 Ave'; IsActive='true' }
Test-Entity -Name 'Suppliers' -Route 'Suppliers' -Create @{ Name='Sup {suffix}'; Phone='03001111111'; Email='sup{suffix}@test.local'; Address='Sup St'; IsActive='true' } -Edit @{ Name='Sup Upd {suffix}'; Phone='03002222222'; Email='sup{suffix}@test.local'; Address='Sup Ave'; IsActive='true' }
Test-Entity -Name 'Customers' -Route 'Customers' -Create @{ Name='Cust {suffix}'; Phone='03003333333'; Email='cust{suffix}@test.local'; Address='Cust St'; IsActive='true' } -Edit @{ Name='Cust Upd {suffix}'; Phone='03004444444'; Email='cust{suffix}@test.local'; Address='Cust Ave'; IsActive='true' }

Write-Host "`nAll Master Data MVC page tests passed!" -ForegroundColor Green
