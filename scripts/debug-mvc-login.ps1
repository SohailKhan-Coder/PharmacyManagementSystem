# Quick debug - run after servers are up
$handler = New-Object System.Net.Http.HttpClientHandler
$handler.AllowAutoRedirect = $false
$handler.UseCookies = $true
$cookieJar = New-Object System.Net.CookieContainer
$handler.CookieContainer = $cookieJar
$client = [System.Net.Http.HttpClient]::new($handler)
$client.BaseAddress = [Uri]'http://localhost:5290'

$loginHtml = $client.GetStringAsync('/Account/Login').Result
if ($loginHtml -match 'name="__RequestVerificationToken"\s+type="hidden"\s+value="([^"]+)"') { $token = $Matches[1] }
else { throw 'no token' }

$form = [System.Net.Http.MultipartFormDataContent]::new()
$form.Add([System.Net.Http.StringContent]::new($token), '__RequestVerificationToken')
$form.Add([System.Net.Http.StringContent]::new('superadmin@pharmacy.local'), 'Email')
$form.Add([System.Net.Http.StringContent]::new('SuperAdmin@123'), 'Password')
$form.Add([System.Net.Http.StringContent]::new('/Categories'), 'ReturnUrl')
$loginResp = $client.PostAsync('/Account/Login', $form).Result
Write-Host "Login: $([int]$loginResp.StatusCode) -> $($loginResp.Headers.Location)"

$createGet = $client.GetAsync('/Categories/Create').Result
Write-Host "Create GET: $([int]$createGet.StatusCode) -> $($createGet.Headers.Location)"

$form2 = [System.Net.Http.MultipartFormDataContent]::new()
if (($createGet.Content.ReadAsStringAsync().Result) -match 'name="__RequestVerificationToken"\s+type="hidden"\s+value="([^"]+)"') { $token2 = $Matches[1] }
$form2.Add([System.Net.Http.StringContent]::new($token2), '__RequestVerificationToken')
$form2.Add([System.Net.Http.StringContent]::new("Cat $(Get-Random)"), 'Name')
$form2.Add([System.Net.Http.StringContent]::new('Test'), 'Description')
$form2.Add([System.Net.Http.StringContent]::new('true'), 'IsActive')
$createPost = $client.PostAsync('/Categories/Create', $form2).Result
Write-Host "Create POST: $([int]$createPost.StatusCode) -> $($createPost.Headers.Location)"
