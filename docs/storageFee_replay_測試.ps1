# ============================================================
# storageFee 串接重放測試：重現前端 Inventory tab 會送給 T2 /freight/storageFee 的請求
# 流程：WMS GetManifestInventory(撈真實列) → 解析 T2 customerUID(比對客戶) → 組 body → 打 T2 → 算 EstFee
# 不靠瀏覽器；確認「WMS 提供的參數能組出合法 T2 請求、拿到 price」。
# ============================================================
$wmsBase = 'http://192.168.1.19:8080/api/Transload'
$wmsTok  = 'eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJ5YWVwLndtcy5jb20iLCJleHAiOjYzOTE1ODk2ODQ4NTQ0OTQ0MSwiZGF0YSI6IjI3NkRDNTYxLUU2NDUtNEVCMS04RDFGLTI3OEU2NzQyRTA4MSJ9.o305Hw8Da0qbZ9iLcNkAXOZH8OJnBL577hiHGJf1a9s'
$t2Base  = 'http://192.168.88.16:667/api/transload'
$whUID   = '4598F8E2-4287-4841-B232-C4C710E4FBCF'
$DC_HDG   = '9feda7ef-adc1-4f45-b05e-20c93b3f164c'   # T2 21 HDG（前端 FIXED_DC_UID）
$EMPTYGUID = '00000000-0000-0000-0000-000000000000'
$Hw = @{ Authorization = "Bearer $wmsTok" }
$norm = { param($s) ($s ?? '').ToString().Trim().ToLower() }
function Say($t,$m){ Write-Host "[$t] $m" }

Write-Host "==== storageFee 重放  wms=$wmsBase  t2=$t2Base  DC=T2 21 HDG ===="

# 1) WMS：挑一張 T2 倉有在庫的 inbound 單 + 第一列在庫 SKU
$target=$null; $hdr=$null
$ml = Invoke-RestMethod -Method Post -Uri "$wmsBase/GetManifestList" -Headers $Hw -ContentType 'application/json' -Body (@{WarehouseUID=$whUID}|ConvertTo-Json)
foreach($m in @($ml.Data)){
  $muid = if($m.ManifestUID){$m.ManifestUID}else{$m.UID}; if(-not $muid){continue}
  $inv = Invoke-RestMethod -Method Get -Uri "$wmsBase/GetManifestInventory" -Headers $Hw -Body @{manifestUID=$muid}
  $hit = @($inv.Data.Items) | Where-Object { $_.Onhand -gt 0 -and $_.AgingDays -gt 0 } | Select-Object -First 1
  if($hit){ $target=$hit; $hdr=$inv.Data; break }
}
if(-not $target){ Say 'FAIL' '找不到有在庫的列'; return }
Say 'PASS' "WMS 列：SKU=$($target.SKU) Onhand=$($target.Onhand) Aging=$($target.AgingDays)d ContainerType=$($target.ContainerType) ContainerSize=$($target.ContainerSize)"
Say 'INFO' "Est 起迄=$($target.EstStartDate)~$($target.EstEndDate) 已結算天數=$($target.SettledDays) 尺寸=$($target.Length)x$($target.Width)x$($target.Height)"
Say 'INFO' "客戶(WMS PartyUID)=$($hdr.CustomerUID)  CustomerName=$($hdr.CustomerName)"

# 2) 解析 T2 customerUID：WMS 客戶(ID/Name) 比對 T2 customers（同前端 common.getCustomers 邏輯）
$custT2=$null
try{
  $wmsCusts = (Invoke-RestMethod -Method Get -Uri "$wmsBase/GetCustomerList" -Headers $Hw).Data
  $wc = @($wmsCusts) | Where-Object { $_.UID -eq $hdr.CustomerUID } | Select-Object -First 1
  $t2Custs = (Invoke-RestMethod -Method Get -Uri "$t2Base/customers").Data
  if($wc){
    $t2c = @($t2Custs) | Where-Object { (& $norm $_.ID) -eq (& $norm $wc.ID) -or (& $norm $_.Name) -eq (& $norm $wc.Name) } | Select-Object -First 1
    if($t2c){ $custT2=$t2c.UID; Say 'PASS' "T2 customerUID=$custT2 (比對 WMS 客戶 ID=$($wc.ID)/Name=$($wc.Name))" }
  }
}catch{ Say 'INFO' "解析 T2 customer 失敗: $($_.Exception.Message)" }
if(-not $custT2){ Say 'INFO' '該客戶無 T2 對應 → 前端會略過(EstFee=—)。改用 RD 給的測試 customerUID 續打。'; $custT2='2B2A9FFB-434C-4767-BFEF-AB64EBF10A6A' }

# 3) 組 body（完全照前端 loadInventory）
$body = @{
  dcUID = $DC_HDG
  customerUID = $custT2
  containerType = if([string]$target.ContainerType){[string]$target.ContainerType}else{$EMPTYGUID}
  containerSize = if([string]$target.ContainerSize){[string]$target.ContainerSize}else{$EMPTYGUID}
  startDate = $target.EstStartDate
  endDate = $target.EstEndDate
  alreadyRepaidDays = [int]($target.SettledDays ?? 0)
  packageInfo = @{ length=[decimal]($target.Length ?? 0); width=[decimal]($target.Width ?? 0); height=[decimal]($target.Height ?? 0); weight=$null }
}
Say 'STEP' '送出 storageFee body：'
$body | ConvertTo-Json -Depth 6

# 4) 打 T2 + 算 EstFee
$r = Invoke-WebRequest -Method Post -Uri "$t2Base/freight/storageFee" -SkipHttpErrorCheck -ContentType 'application/json' -Body ($body|ConvertTo-Json -Depth 6)
Say 'STEP' "T2 回應 HTTP $($r.StatusCode)："
$r.Content
try{
  $price = ($r.Content|ConvertFrom-Json).Data.price
  if($price -ne $null){ $est = [decimal]$price * $target.Onhand * $target.AgingDays; Say 'RESULT' "price=$price → EstFee = $price × Onhand($($target.Onhand)) × Aging($($target.AgingDays)) = $est" }
}catch{}
Write-Host "==== 結束（price=0 屬正常：該 customer/dc/container 尚無費率；待測試資料）===="
