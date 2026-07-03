# WMS 倉儲結算回寫對接文件（給 T2 RD）

Storage 開票（`orders/storage-charge`）完成後，把結算結果回寫 WMS 的契約。
回寫後 WMS 端的 Aging / Last Charged Date 會自動前進、前端 Daily Detail 的 Paid 段以這份快照顯示（不再用現行費率重算）。

- 測試機：`http://192.168.1.19:8080/api/Transload/...`
- 正式機：`https://wms.capbarbell.com:8066/api/Transload/...`
- 認證：WMS JWT（S2S 服務帳號 token），Header `Authorization: Bearer {token}`
- 回應信封一律 `{ IsComplete, Code, Message, Data }`；失敗為 HTTP 400 + `Code:-1`

---

## 開票流程（建議）

1. **取數**：`POST /api/Transload/GetStorageSummary`（跨 manifest，每 VesselManifest 一列）或
   `GET /api/Transload/GetStorageDailyEvents?manifestUID=&settleDate=`（單一 manifest 逐日在庫）。
   計費 key = **`VesselManifestUID`**（WMS_Vessel_Manifest.UID，一櫃一 SKU 一行）。
2. **算費**：T2 端以 `freight/storageFeeList` / `storageCostList` 逐日計算（day 1 = 入倉日 BillingStartDate；
   已結算段 = day ≤ (LastSettledDate − BillingStartDate + 1) 要跳過，不重複收）。
3. **開票**：T2 建 service line + Invoice。
4. **回寫 WMS**（本文件重點）：呼叫 **`POST /api/Transload/UpsertSettlement`**，每個 VesselManifestUID 一筆，
   帶本期彙總 + **DailyDetails 逐日快照**。
5. **刪發票**：`POST /api/Transload/VoidSettlement`（key = SourceRef）→ 該發票所有結算列＋逐日快照軟刪、aging 自動還原。

> ⚠️ 若 storage-charge 完成後**不回寫**，WMS 的 Last Charged Date 不會前進：下次取數會把同區間再列為未結算
> （T2 端冪等會 skip，但 WMS 帳面與前端 Paid 段不會更新）。回寫是流程必要步驟。

---

## POST /api/Transload/UpsertSettlement

```json
{
  "CreatedBy": "t2-billing",                  // T2 操作者帳號（S2S 共用 token 無法識別操作者）
  "Settlements": [{
    "VesselManifestUID": "781523fc-9da4-4a88-80bd-eb725bb56aa7",   // ✅ 必填，計費 key
    "SettledDate": "2026-06-15",              // ✅ 必填；幂等鍵 = VesselManifestUID + SettledDate，重打=更新
    "PeriodStart": "2026-06-01",              // 選填：本期起（首次=入倉日；續期=上次結算日+1）
    "PeriodEnd": "2026-06-15",                // 選填：本期迄（= SettledDate / Charge Thru Date）
    "SettledDays": 15,                        // 本期結算天數
    "SettledAmount": 225.00,                  // 本期金額（T2 算好帶入，WMS 只存不重算）
    "SourceRef": "INV-2026-0615-0001",        // 發票編號/識別 —— VoidSettlement 以此為 key
    "InvoiceUID": "11111111-2222-3333-4444-555555555555",   // T2 發票 UID（GUID；與 SourceRef 並存）
    "DailyDetails": [                         // ⭐ 開票逐日快照，一天一筆，涵蓋本期計費區間
      { "Date": "2026-06-01", "DayStatus": "Free",   "Onhand": 45, "UOM": "PALLET",
        "Rate": 0.0, "Amount": 0.0,  "Cost": 0.05, "CostAmount": 2.25,
        "RunningAmount": 0.0,  "RunningCost": 2.25 },
      { "Date": "2026-06-11", "DayStatus": "Charge", "Onhand": 45, "UOM": "PALLET",
        "Rate": 1.0, "Amount": 45.0, "Cost": 0.05, "CostAmount": 2.25,
        "RunningAmount": 45.0, "RunningCost": 24.75 }
      // ... 每日一筆到 PeriodEnd；尾筆 RunningAmount 應 = SettledAmount
    ]
  }]
}
```

### DailyDetails[] 欄位

| 欄位 | 型別 | 說明 |
|---|---|---|
| `Date` | date ✅ | 該日 |
| `DayStatus` | string | `Free` / `Charge`（開票當下判定快照） |
| `Onhand` | int ✅ | 該日在庫（包裝單位數） |
| `UOM` | string | 如 `PALLET` |
| `Rate` | decimal | Rate/day 單位費率（free day = 0） |
| `Amount` | decimal | Daily Amt = Rate × Onhand |
| `Cost` | decimal | Cost/day 單位成本（成本無 free day） |
| `CostAmount` | decimal | Daily Cost = Cost × Onhand |
| `RunningAmount` | decimal | 段內累計金額 |
| `RunningCost` | decimal | 段內累計成本 |

### 行為

- **幂等**：同 `VesselManifestUID + SettledDate` 重打 = 表頭更新、**DailyDetails 整批覆蓋**（先刪後插，不會累加）。
- `OnhandAtSettle`（結算當下在庫）由 **WMS 自算**，不用帶。
- 批次逐筆獨立：一筆失敗不影響其他筆。

### Response

```json
{ "IsComplete": true, "Code": 0, "Data": [
  { "VesselManifestUID": "781523fc-...", "Onhand": 40, "Success": true, "Message": null }
]}
```
`Onhand` = 結算當下在庫量；`-1` = VesselManifestUID 不存在。

---

## POST /api/Transload/VoidSettlement（刪發票）

```json
{ "CreatedBy": "t2-billing", "SourceRef": "INV-2026-0615-0001" }
```

同一 `SourceRef` 的所有結算列（表頭＋逐日快照）一起軟刪；回 `{ SourceRef, VoidedCount }`。
作廢後該 vm 的 aging 自動退回上一次有效結算（或入倉日），前端 Paid 段該發票整組消失。

---

## WMS 端讀取（供對照驗證）

- `GET /api/Transload/GetStorageDailyEvents?manifestUID={GUID}&settleDate=`：每個 `Products[]` 的
  `Settled[]` 會原樣回上面存的快照（+ `SettledDate` / `InvoiceUID` / `SourceRef`），
  只回 `SettledDate ≤ settleDate` 且未作廢者——回溯查歷史日期時之後的結算不會出現。
- `POST /api/Transload/GetStorageSummary`：`LastSettledDate` / `SettledDays` / `SettledStorageFee`（= SettledAmount 累計）
  來自結算表頭，回寫後即時反映；AgingDays 從最晚結算日重新起算。

---

## 附註（storage-charge 端已知待收斂項）

1. 前端目前送 `orders/storage-charge` 的 `Lines[].WmsUID` 恆為空——WMS 逐日資料是 vm 彙總，無 payload 粒度；
   關聯請用 `Items[].VesselManifestUID`。
2. 費率為 0 的非 free 天也會送 $0 line，T2 端請自行決定 skip 或入帳。
3. 本文件的回寫（第 4 步）建議由 storage-charge 服務端在開票成功後執行。
