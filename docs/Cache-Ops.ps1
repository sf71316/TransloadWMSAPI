<#
.SYNOPSIS
  WMS 快取維運工具（重整 / 進度 / 健康檢查）。
  請在「站台主機本地端」執行 → 走 localhost，通過 CacheController 的 [InternalOnly] 把關。
  HTTP 透過 curl.exe 發送（主機較舊、無內建 curl 時用 -CurlPath 指定你下載的 curl.exe）；憑證以 curl -k 跳過。
  需 PowerShell 3.0+（用 ConvertFrom-Json 解析回應）。

.PARAMETER Action   reload(預設) | status | health
.PARAMETER Scope    重整範圍，可逗號多選：all(預設) / geo / party / warehouse / product
.PARAMETER BaseUrl  站台本地網址（預設 https://localhost:8066）。若 IIS 綁定為主機名稱而非 *，localhost 連不到時改用實際網址。
.PARAMETER Token    health 需要的 JWT（reload/status 不需要）。
.PARAMETER CurlPath curl.exe 路徑（預設 'curl' 從 PATH 找；否則給完整路徑，例 C:\tools\curl.exe）。

.EXAMPLE
  .\Cache-Ops.ps1 -CurlPath "C:\tools\curl.exe"                       # 重整全部並監看到完成
  .\Cache-Ops.ps1 -Scope party -CurlPath "C:\tools\curl.exe"          # 只重整 party 分組
  .\Cache-Ops.ps1 -Scope product,party -CurlPath "C:\tools\curl.exe"  # 多選
  .\Cache-Ops.ps1 -Action status -CurlPath "C:\tools\curl.exe"        # 看目前進度
  .\Cache-Ops.ps1 -Action health -Token "<jwt>" -CurlPath "C:\tools\curl.exe"
#>
[CmdletBinding()]
param(
    [ValidateSet('reload', 'status', 'health')]
    [string]$Action = 'reload',
    [string]$Scope = 'all',
    [string]$BaseUrl = 'https://localhost:8066',
    [string]$Token = '',
    [string]$CurlPath = 'curl',
    [int]$PollMs = 700,
    [int]$TimeoutSec = 1800,
    [int]$HttpTimeoutSec = 120
)

$ErrorActionPreference = 'Stop'
$BaseUrl = $BaseUrl.TrimEnd('/')

# 確認 curl 可用
$curlCmd = Get-Command $CurlPath -ErrorAction SilentlyContinue
if (-not $curlCmd) {
    Write-Host "找不到 curl：'$CurlPath'。請用 -CurlPath 指定 curl.exe 完整路徑(例：-CurlPath 'C:\tools\curl.exe')。" -ForegroundColor Red
    exit 1
}

# 透過 curl 呼叫 API，回傳已解析的物件。-k 跳過憑證；-w 取 http_code 判斷成敗。
function Invoke-Api {
    param([string]$Path, [string]$Method = 'GET', [string]$BearerToken = '')
    $uri = "$BaseUrl/api/$Path"
    $cargs = @('-s', '-k', '--max-time', "$HttpTimeoutSec", '-X', $Method)
    if ($BearerToken) { $cargs += @('-H', "Authorization: Bearer $BearerToken") }
    $cargs += @('-w', "`n%{http_code}", $uri)

    $out = & $CurlPath @cargs 2>$null
    if ($LASTEXITCODE -ne 0) {
        $hint = if ($LASTEXITCODE -eq 28) {
            "逾時(--max-time ${HttpTimeoutSec}s)。Health 的 DB 計數較重(多表 COUNT)，DB 忙時可加大 -HttpTimeoutSec 或稍後再試。"
        }
        else { "確認站台已啟動、BaseUrl/CurlPath 正確。" }
        throw "curl 失敗(exit $LASTEXITCODE)：$Method $uri — $hint"
    }
    $out = @($out)
    $code = ($out[-1]).ToString().Trim()
    $bodyText = if ($out.Count -gt 1) { ($out[0..($out.Count - 2)] -join "`n") } else { '' }
    if ($code -notmatch '^2\d\d$') {
        throw "HTTP $code：$bodyText"
    }
    if ([string]::IsNullOrWhiteSpace($bodyText)) { return $null }
    return $bodyText | ConvertFrom-Json
}

Write-Host "== WMS 快取維運 ($Action) @ $BaseUrl  [curl: $($curlCmd.Source)] ==" -ForegroundColor White

try {
    switch ($Action) {

    'reload' {
        Write-Host "觸發重整：scope=$Scope" -ForegroundColor Cyan
        $r = Invoke-Api "Cache/Reload?scope=$Scope"
        if (-not $r.Data.Queued) {
            Write-Host "未排入：$($r.Data.Message)" -ForegroundColor Yellow
            break
        }
        Write-Host ("已排入。分組=[{0}]  類別={1}" -f ($r.Data.Scope -join ','), ($r.Data.Keys -join ',')) -ForegroundColor Cyan
        Write-Host "重整期間一般功能會顯示『準備中』，完成後自動恢復。監看中..." -ForegroundColor DarkGray

        $deadline = (Get-Date).AddSeconds($TimeoutSec)
        $last = $null
        $s = $null
        while ($true) {
            Start-Sleep -Milliseconds $PollMs
            $s = (Invoke-Api "Cache/Status").Data
            $cur = if ($s.CurrentKey) { $s.CurrentKey } else { '-' }
            $line = "  進度 {0}/{1}  目前={2}  已耗時={3}s  Init={4}" -f `
                $s.CompletedSteps, $s.TotalSteps, $cur, $s.ElapsedSec, $s.IsInitialized
            if ($line -ne $last) { Write-Host $line; $last = $line }
            if (-not $s.IsReloading -and $s.CompletedSteps -gt 0) { break }
            if ((Get-Date) -gt $deadline) {
                Write-Host "逾時($TimeoutSec s)，仍在重整。可改用 -Action status 續看。" -ForegroundColor Yellow
                break
            }
        }
        if ($s -and -not $s.IsReloading -and $s.CompletedSteps -gt 0) {
            $fail = @($s.Completed | Where-Object { -not $_.Ok })
            $color = if ($fail.Count -eq 0) { 'Green' } else { 'Yellow' }
            Write-Host ("完成。Init={0}，各類耗時：" -f $s.IsInitialized) -ForegroundColor $color
            $s.Completed | ForEach-Object {
                $mark = if ($_.Ok) { '' } else { '  <== 失敗!' }
                Write-Host ("  {0,-26} {1,7} ms{2}" -f $_.Key, $_.Ms, $mark)
            }
            if ($fail.Count -gt 0) { Write-Host "有類別重整失敗，請查 NLog / 重試該分組。" -ForegroundColor Yellow }
        }
    }

    'status' {
        $s = (Invoke-Api "Cache/Status").Data
        Write-Host ("IsInitialized={0}  IsReloading={1}  進度={2}/{3}  目前={4}  已耗時={5}s" -f `
                $s.IsInitialized, $s.IsReloading, $s.CompletedSteps, $s.TotalSteps, $s.CurrentKey, $s.ElapsedSec)
        if ($s.Completed) {
            $s.Completed | ForEach-Object { Write-Host ("  {0,-26} {1,7} ms{2}" -f $_.Key, $_.Ms, $(if ($_.Ok) { '' } else { '  <== 失敗!' })) }
        }
    }

    'health' {
        if (-not $Token) {
            Write-Host "Health 需要 token：-Token `"<jwt>`"（reload/status 不需要）" -ForegroundColor Yellow
            break
        }
        $d = (Invoke-Api "Cache/Health" -BearerToken $Token).Data
        Write-Host "IsInitialized=$($d.IsInitialized)"
        $d.Caches | Format-Table Type, RedisCount, DbCount, Status -AutoSize
        $bad = @($d.Caches | Where-Object { $_.Status -eq 'EMPTY!' -or $_.Status -eq 'DIFF' })
        $na = @($d.Caches | Where-Object { $_.Status -eq 'n/a' })
        if ($bad.Count -gt 0) { Write-Host "注意：有 EMPTY!/DIFF 的類別，建議重整。" -ForegroundColor Yellow }
        elseif ($na.Count -eq @($d.Caches).Count) { Write-Host "DB 筆數取不到(token 無效 / DB 連線問題)，僅顯示 Redis 筆數。" -ForegroundColor Yellow }
        else { Write-Host "各類 Redis vs DB 一致(n/a 者除外)。" -ForegroundColor Green }
    }
    }
}
catch {
    Write-Host "錯誤：$($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
