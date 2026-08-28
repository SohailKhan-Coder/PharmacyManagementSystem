# Sales, invoice, and returns MVC smoke test (requires API + MVC running)
$ErrorActionPreference = 'Stop'
$apiBase = 'http://localhost:5272'
$mvcBase = 'http://localhost:5290'
$cookie = Join-Path $PSScriptRoot 'sales-test-cookies.txt'
if (Test-Path $cookie) { Remove-Item $cookie -Force }
$suffix = [guid]::NewGuid().ToString('N').Substring(0, 8)

function Get-TokenFromHtml([string]$Html) {
    if ($Html -match 'name="__RequestVerificationToken"\s+type="hidden"\s+value="([^"]+)"') { return $Matches[1] }
    throw 'Anti-forgery token not found'
}

function Invoke-MvcPage {
    param([string]$Url, [string]$OutFile, [switch]$Post, [hashtable]$Fields)
    $headerFile = "$OutFile.headers"
    $args = @('-s', '-D', $headerFile, '-c', $cookie, '-b', $cookie, '-w', "`nHTTP:%{http_code}`n", '-o', $OutFile)
    if ($Post) {
        $args += @('-X', 'POST', '-H', 'Content-Type: application/x-www-form-urlencoded')
        foreach ($k in $Fields.Keys) { $args += @('--data-urlencode', "$k=$($Fields[$k])") }
    }
    $args += $Url
    $output = & curl.exe @args 2>&1
    $code = [int]($output | Select-String 'HTTP:(\d+)' | ForEach-Object { $_.Matches[0].Groups[1].Value })
    $location = $null
    if (Test-Path $headerFile) {
        $headerText = Get-Content $headerFile -Raw
        if ($headerText -match '(?im)^Location:\s*(.+)$') { $location = $Matches[1].Trim() }
        Remove-Item $headerFile -Force -ErrorAction SilentlyContinue
    }
    return [PSCustomObject]@{ StatusCode = $code; Location = $location }
}

Write-Host '=== Login ===' -ForegroundColor Cyan
Invoke-MvcPage -Url "$mvcBase/Account/Login" -OutFile (Join-Path $PSScriptRoot 'st-login.html') | Out-Null
$token = Get-TokenFromHtml (Get-Content (Join-Path $PSScriptRoot 'st-login.html') -Raw)
$login = Invoke-MvcPage -Url "$mvcBase/Account/Login" -Post -OutFile (Join-Path $PSScriptRoot 'st-post-login.html') -Fields @{
    '__RequestVerificationToken' = $token
    Email = 'superadmin@pharmacy.local'
    Password = 'SuperAdmin@123'
    ReturnUrl = '/Sales'
}
if ($login.StatusCode -notin 200, 302) { throw "Login failed: $($login.StatusCode)" }
Write-Host 'Login OK' -ForegroundColor Green

Write-Host "`n=== Seed API data ===" -ForegroundColor Cyan
$loginApi = Invoke-RestMethod -Uri "$apiBase/api/auth/login" -Method POST -ContentType 'application/json' -Body (@{ email='superadmin@pharmacy.local'; password='SuperAdmin@123' } | ConvertTo-Json)
$headers = @{ Authorization = "Bearer $($loginApi.token)" }

$cat = Invoke-RestMethod -Uri "$apiBase/api/categories" -Method POST -Headers $headers -ContentType 'application/json' -Body (@{ name="Cat $suffix"; isActive=$true } | ConvertTo-Json)
$co = Invoke-RestMethod -Uri "$apiBase/api/companies" -Method POST -Headers $headers -ContentType 'application/json' -Body (@{ name="Co $suffix"; isActive=$true } | ConvertTo-Json)
$sup = Invoke-RestMethod -Uri "$apiBase/api/suppliers" -Method POST -Headers $headers -ContentType 'application/json' -Body (@{ name="Sup $suffix"; isActive=$true } | ConvertTo-Json)
$cust = Invoke-RestMethod -Uri "$apiBase/api/customers" -Method POST -Headers $headers -ContentType 'application/json' -Body (@{ name="Cust $suffix"; phone='03001234567'; isActive=$true } | ConvertTo-Json)
$med = Invoke-RestMethod -Uri "$apiBase/api/medicines" -Method POST -Headers $headers -ContentType 'application/json' -Body (@{ name="Med $suffix"; barcode="BAR-$suffix"; categoryId=$cat.id; companyId=$co.id; reorderLevel=10; isActive=$true } | ConvertTo-Json)

$purchase = Invoke-RestMethod -Uri "$apiBase/api/purchases" -Method POST -Headers $headers -ContentType 'application/json' -Body (@{
    invoiceNumber = "PUR-$suffix"; supplierId = $sup.id; purchaseDate = (Get-Date).ToString('yyyy-MM-dd')
    discount = 0; paymentStatus = 1
    items = @(@{ medicineId = $med.id; batchNumber = "B-$suffix"; expiryDate = (Get-Date).AddYears(1).ToString('yyyy-MM-dd'); quantity = 100; purchasePrice = 10; salePrice = 20 })
} | ConvertTo-Json -Depth 5)

$stockBefore = (Invoke-RestMethod -Uri "$apiBase/api/inventory/stock/medicines/$($med.id)" -Headers $headers).totalRemainingQuantity
Write-Host "Stock after purchase: $stockBefore"

$sale = Invoke-RestMethod -Uri "$apiBase/api/sales" -Method POST -Headers $headers -ContentType 'application/json' -Body (@{
    invoiceNumber = "SALE-$suffix"; customerId = $cust.id; saleDate = (Get-Date).ToUniversalTime().ToString('o')
    discount = 0; tax = 0; paymentMethod = 0; paymentStatus = 1
    items = @(@{ medicineId = $med.id; quantity = 25 })
} | ConvertTo-Json -Depth 5)

$stockAfterSale = (Invoke-RestMethod -Uri "$apiBase/api/inventory/stock/medicines/$($med.id)" -Headers $headers).totalRemainingQuantity
Write-Host "Stock after sale: $stockAfterSale (expected $($stockBefore - 25))"
if ($stockAfterSale -ne ($stockBefore - 25)) { throw 'Sale did not reduce inventory correctly' }

Write-Host "`n=== Sales History MVC ===" -ForegroundColor Cyan
$index = Invoke-MvcPage -Url "$mvcBase/Sales?search=$suffix" -OutFile (Join-Path $PSScriptRoot 'st-sales-index.html')
if ($index.StatusCode -ne 200) { throw "Sales Index failed" }
$html = Get-Content (Join-Path $PSScriptRoot 'st-sales-index.html') -Raw
if ($html -notmatch "SALE-$suffix") { throw 'Sales Index missing sale' }
Write-Host '  Sales Index OK'

$details = Invoke-MvcPage -Url "$mvcBase/Sales/Details/$($sale.id)" -OutFile (Join-Path $PSScriptRoot 'st-sales-details.html')
if ($details.StatusCode -ne 200 -or (Get-Content (Join-Path $PSScriptRoot 'st-sales-details.html') -Raw) -notmatch "Med $suffix") { throw 'Sales Details failed' }
Write-Host '  Sales Details OK'

$invoice = Invoke-MvcPage -Url "$mvcBase/Sales/Invoice/$($sale.id)" -OutFile (Join-Path $PSScriptRoot 'st-sales-invoice.html')
if ($invoice.StatusCode -ne 200 -or (Get-Content (Join-Path $PSScriptRoot 'st-sales-invoice.html') -Raw) -notmatch 'Sales Invoice') { throw 'Invoice page failed' }
Write-Host '  Invoice OK'

Write-Host "`n=== Sales Return MVC ===" -ForegroundColor Cyan
$srCreate = Invoke-MvcPage -Url "$mvcBase/SalesReturns/Create?saleId=$($sale.id)" -OutFile (Join-Path $PSScriptRoot 'st-sr-create.html')
if ($srCreate.StatusCode -ne 200) { throw 'Sales Return Create GET failed' }
$token = Get-TokenFromHtml (Get-Content (Join-Path $PSScriptRoot 'st-sr-create.html') -Raw)
$saleItemId = $sale.items[0].id
$srPost = Invoke-MvcPage -Url "$mvcBase/SalesReturns/Create" -Post -OutFile (Join-Path $PSScriptRoot 'st-sr-post.html') -Fields @{
    '__RequestVerificationToken' = $token
    SaleId = $sale.id
    ReturnNumber = "SR-$suffix"
    ReturnDate = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm')
    Reason = 'Customer return'
    'Lines[0].Selected' = 'true'
    'Lines[0].SaleItemId' = $saleItemId
    'Lines[0].ReturnQuantity' = '10'
    'Lines[0].ItemReason' = 'Unopened package'
}
if ($srPost.StatusCode -notin 200, 302) { throw "Sales Return POST failed: $($srPost.StatusCode)" }
Write-Host '  Sales Return Create OK'

$stockAfterSr = (Invoke-RestMethod -Uri "$apiBase/api/inventory/stock/medicines/$($med.id)" -Headers $headers).totalRemainingQuantity
Write-Host "Stock after sales return: $stockAfterSr (expected $($stockAfterSale + 10))"
if ($stockAfterSr -ne ($stockAfterSale + 10)) { throw 'Sales return did not restore inventory' }

$srIndex = Invoke-MvcPage -Url "$mvcBase/SalesReturns?search=$suffix" -OutFile (Join-Path $PSScriptRoot 'st-sr-index.html')
if ($srIndex.StatusCode -ne 200 -or (Get-Content (Join-Path $PSScriptRoot 'st-sr-index.html') -Raw) -notmatch "SR-$suffix") { throw 'Sales Returns Index failed' }
Write-Host '  Sales Returns Index OK'

Write-Host "`n=== Purchase Return MVC ===" -ForegroundColor Cyan
$prCreate = Invoke-MvcPage -Url "$mvcBase/PurchaseReturns/Create?purchaseId=$($purchase.id)" -OutFile (Join-Path $PSScriptRoot 'st-pr-create.html')
if ($prCreate.StatusCode -ne 200) { throw 'Purchase Return Create GET failed' }
$token = Get-TokenFromHtml (Get-Content (Join-Path $PSScriptRoot 'st-pr-create.html') -Raw)
$purchaseItemId = $purchase.items[0].id
$prPost = Invoke-MvcPage -Url "$mvcBase/PurchaseReturns/Create" -Post -OutFile (Join-Path $PSScriptRoot 'st-pr-post.html') -Fields @{
    '__RequestVerificationToken' = $token
    PurchaseId = $purchase.id
    ReturnNumber = "PR-$suffix"
    ReturnDate = (Get-Date).ToString('yyyy-MM-dd')
    Reason = 'Damaged'
    'Lines[0].Selected' = 'true'
    'Lines[0].PurchaseItemId' = $purchaseItemId
    'Lines[0].ReturnQuantity' = '15'
    'Lines[0].ItemReason' = 'Damaged boxes'
}
if ($prPost.StatusCode -notin 200, 302) { throw "Purchase Return POST failed: $($prPost.StatusCode)" }
Write-Host '  Purchase Return Create OK'

$stockAfterPr = (Invoke-RestMethod -Uri "$apiBase/api/inventory/stock/medicines/$($med.id)" -Headers $headers).totalRemainingQuantity
Write-Host "Stock after purchase return: $stockAfterPr (expected $($stockAfterSr - 15))"
if ($stockAfterPr -ne ($stockAfterSr - 15)) { throw 'Purchase return did not reduce inventory' }

$prIndex = Invoke-MvcPage -Url "$mvcBase/PurchaseReturns?search=$suffix" -OutFile (Join-Path $PSScriptRoot 'st-pr-index.html')
if ($prIndex.StatusCode -ne 200 -or (Get-Content (Join-Path $PSScriptRoot 'st-pr-index.html') -Raw) -notmatch "PR-$suffix") { throw 'Purchase Returns Index failed' }
Write-Host '  Purchase Returns Index OK'

Write-Host "`nAll sales/returns MVC tests passed!" -ForegroundColor Green
