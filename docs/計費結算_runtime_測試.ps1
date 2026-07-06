# ============================================================
# 計費/結算 runtime 全鏈測試（重啟 API 後執行）
# 驗證：UpsertSettlement(HTTP) → 結算當下算 OnhandAtSettle/denorm → 各 aging 從結算日起算 → 清理測試列
# 用法：重啟 API 後，PowerShell 直接跑這支。會自動挑一筆 T2 倉、有在庫的 VesselManifest 來測。
# 失敗不致命（每步印 PASS/FAIL/INFO），最後一定清掉自己寫的測試結算列。
# ============================================================

# ---- 參數（依你重啟的 API 環境改 $base；token 用前端固定測試 token）----
$base    = 'http://192.168.1.19:8080/api/Transload'   # 測試機；本機 IIS Express 改 'http://localhost:8081/api/Transload'
$token   = 'eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJ5YWVwLndtcy5jb20iLCJleHAiOjYzOTE1ODk2ODQ4NTQ0OTQ0MSwiZGF0YSI6IjI3NkRDNTYxLUU2NDUtNEVCMS04RDFGLTI3OEU2NzQyRTA4MSJ9.o305Hw8Da0qbZ9iLcNkAXOZH8OJnBL577hiHGJf1a9s'
$whUID   = '4598F8E2-4287-4841-B232-C4C710E4FBCF'      # T2 Warhouse
$sqlSrv  = '192.168.1.21'; $sqlDb = 'WMS'; $sqlUser = 'sa'; $sqlPwd = 'Twcp5566'   # API 連的 DB（核對/清理用）
$marker  = 'RUNTIME-TEST'                              # 本次測試列 SourceRef 前綴（清理依據）
$today   = (Get-Date).Date.ToString('yyyy-MM-dd')
$srcRef  = "$marker-$((Get-Date).ToString('yyyyMMddHHmmss'))"

$H = @{ Authorization = "Bearer $token" }
function Say($tag,$msg){ Write-Host "[$tag] $msg" }
function GET($action,$q){ Invoke-RestMethod -Method Get -Uri "$base/$action" -Headers $H -Body $q -ErrorAction Stop }
function POSTj($action,$obj){ Invoke-RestMethod -Method Post -Uri "$base/$action" -Headers $H -ContentType 'application/json' -Body ($obj|ConvertTo-Json -Depth 8) -ErrorAction Stop }

Write-Host "==== 計費/結算 runtime 測試  base=$base  today=$today  srcRef=$srcRef ===="

# ---------- 0) 連通性 ----------
try { $st = Invoke-RestMethod -Method Get -Uri "$base/../Cache/Status" -ErrorAction Stop; Say 'INFO' "Cache 狀態: $($st | ConvertTo-Json -Compress)" } catch { Say 'INFO' 'Cache/Status 取不到（可略）' }

# ---------- 1) 挑一筆 T2 倉、有在庫且 AgingDays>0 的 VesselManifest ----------
Say 'STEP' '1) 找測試目標（GetManifestList → GetManifestInventory，挑 Onhand>0 且 AgingDays>0 的列）'
$target = $null
try {
  $ml = POSTj 'GetManifestList' @{ WarehouseUID = $whUID }
  $manis = @($ml.Data)
  Say 'INFO' "Inbound manifest 數: $($manis.Count)"
  foreach($m in $manis){
    $muid = if($m.ManifestUID){$m.ManifestUID}else{$m.UID}
    if(-not $muid){ continue }
    $inv = GET 'GetManifestInventory' @{ manifestUID = $muid }
    $hit = @($inv.Data.Items) | Where-Object { $_.Onhand -gt 0 -and $_.AgingDays -gt 0 } | Select-Object -First 1
    if($hit){ $target = [pscustomobject]@{ ManifestUID=$muid; Vm=$hit.VesselManifestUID; SKU=$hit.SKU; AgingBefore=$hit.AgingDays; Onhand=$hit.Onhand }; break }
  }
} catch { Say 'FAIL' "找目標失敗: $($_.Exception.Message)" }

if(-not $target){ Say 'FAIL' '找不到「有在庫且 AgingDays>0」的 VesselManifest，無法測 aging 位移。請先確認 T2 倉有在庫資料。'; return }
Say 'PASS' "目標 vm=$($target.Vm)  SKU=$($target.SKU)  Onhand=$($target.Onhand)  AgingBefore=$($target.AgingBefore) d"

# ---------- 2) UpsertSettlement（HTTP，SettledDate=今天 → 之後 aging 應≈0）----------
Say 'STEP' '2) 呼叫 UpsertSettlement（SettledDate=今天）'
$onhandAtSettle = $null
try {
  $body = @{ CreatedBy = $marker; Settlements = @(@{
      VesselManifestUID = $target.Vm; SettledDate = $today; PeriodStart = $today; PeriodEnd = $today;
      SettledDays = 1; SettledAmount = 0.01; SourceRef = $srcRef }) }
  $up = POSTj 'UpsertSettlement' $body
  $row0 = @($up.Data)[0]
  $onhandAtSettle = $row0.Onhand
  if($row0.Success -and $row0.Onhand -ge 0){ Say 'PASS' "UpsertSettlement OK，OnhandAtSettle=$($row0.Onhand)" }
  else { Say 'FAIL' "UpsertSettlement 回失敗: $($row0 | ConvertTo-Json -Compress)" }
} catch { Say 'FAIL' "UpsertSettlement 例外: $($_.Exception.Message)" }

# ---------- 3) 再查 Inventory tab → AgingDays 應位移到 ≈0、已結算欄出現 ----------
Say 'STEP' '3) 重查 GetManifestInventory → 驗 AgingDays 位移 + 已結算天數/金額/最晚結算日'
try {
  $inv2 = GET 'GetManifestInventory' @{ manifestUID = $target.ManifestUID }
  $after = @($inv2.Data.Items) | Where-Object { $_.VesselManifestUID -eq $target.Vm } | Select-Object -First 1
  if($after){
    Say 'INFO' "AfterAging=$($after.AgingDays) d  SettledDays=$($after.SettledDays)  SettledStorageFee=$($after.SettledStorageFee)  LastSettledDate=$($after.LastSettledDate)"
    if($after.AgingDays -lt $target.AgingBefore -and $after.AgingDays -le 1){ Say 'PASS' "Inventory aging 已從結算日起算（$($target.AgingBefore)→$($after.AgingDays) d）" }
    else { Say 'FAIL' "aging 未如預期位移（before=$($target.AgingBefore) after=$($after.AgingDays)）" }
    if($after.SettledDays -ge 1 -and $after.LastSettledDate -eq $today){ Say 'PASS' '已結算天數/最晚結算日 正確' } else { Say 'FAIL' '已結算欄不符' }
  } else { Say 'FAIL' '重查找不到該 vm 列' }
} catch { Say 'FAIL' "重查 Inventory 例外: $($_.Exception.Message)" }

# ---------- 4) Inbound detail Received 在庫 aging 也應位移 ----------
Say 'STEP' '4) GetManifestReceivedDetail → 該 SKU 的在庫 aging 應≈0'
try {
  $rd = GET 'GetManifestReceivedDetail' @{ manifestUID = $target.ManifestUID }
  $items = @(); foreach($c in @($rd.Data.Containers)){ $items += @($c.Items) }
  $ri = $items | Where-Object { $_.SKU -eq $target.SKU -and $_.AgingDays -le 1 } | Select-Object -First 1
  if($ri){ Say 'PASS' "Inbound detail Received aging 已位移（SKU=$($target.SKU) aging=$($ri.AgingDays) d）" }
  else { Say 'INFO' "Received 明細未見 aging≈0（可能該 SKU 跨多 vm/批，部分未結算）；列出供人工核對：" ; $items | ForEach-Object { Say 'INFO' "  SKU=$($_.SKU) aging=$($_.AgingDays)" } }
} catch { Say 'FAIL' "GetManifestReceivedDetail 例外: $($_.Exception.Message)" }

# ---------- 5) SQL 核對結算列（denorm/OnhandAtSettle/SettledAmount）----------
Say 'STEP' '5) SQL 核對結算歷程列'
$q5 = "SET NOCOUNT ON; SELECT VesselManifestUID,PartyUID,WarehouseUID,ItemUID,CONVERT(varchar,SettledDate,23) SettledDate,SettledDays,OnhandAtSettle,SettledAmount,SourceRef,Status,CreatedBy FROM WMS_Vessel_Manifest_Settlement WHERE SourceRef='$srcRef';"
sqlcmd -S $sqlSrv -U $sqlUser -P $sqlPwd -d $sqlDb -I -W -Q $q5

# ---------- 6) 清理：刪掉本次測試結算列（避免污染 aging）----------
Say 'STEP' '6) 清理測試結算列'
$q6 = "DELETE FROM WMS_Vessel_Manifest_Settlement WHERE SourceRef='$srcRef'; SELECT @@ROWCOUNT AS Deleted;"
sqlcmd -S $sqlSrv -U $sqlUser -P $sqlPwd -d $sqlDb -I -W -Q $q6
Say 'INFO' '清理完成（上面 Deleted 應=1）。再點一次該單 Inventory tab，aging 應回到原值。'

Write-Host "==== 測試結束 ===="

# ============================================================
# 另：Phase 2「收貨寫 vm」是新 code path，backfill 不算數。重啟 API 後請「用 UI 收一筆新貨」，再跑：
#   sqlcmd -S 192.168.1.21 -U sa -P Twcp5566 -d WMS -I -W -Q "
#   SELECT TOP 5 pl.UID, pl.VesselManifestUID, pl.CreatedOn
#   FROM WMS_PayLoad pl WHERE pl.Type=1 AND pl.VesselManifestUID IS NOT NULL
#   ORDER BY pl.CreatedOn DESC;"
#   → 最新那筆(剛收的)應有 VesselManifestUID（非 backfill）。
#
# 另：出庫 dwell（Shipment detail / Inbound detail Outbound）位移需「已出貨的 vm + 結算日落在收→出之間」，
#   情境較特殊，先以上面在庫 aging 位移確認主鏈；dwell 之後有真實已結算+已出貨資料再驗。
# ============================================================
