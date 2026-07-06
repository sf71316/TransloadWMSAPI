# GetManifestInventory API（供 T2 開發票取數）

依一張 inbound 收貨單，回每個 **VesselManifest（= 計費單位/收貨行）** 的在庫量、未結算天數、已結算紀錄與櫃型/尺寸，作為 T2 計算倉儲費與開發票的依據。

## Request

```
GET /api/Transload/GetManifestInventory?manifestUID={GUID}
Authorization: Bearer {WMS JWT}
```

| 參數 | 型別 | 必填 | 說明 |
|---|---|---|---|
| manifestUID | GUID | ✅ | WMS inbound Manifest 的 UID（Type=1 收貨單）。 |

## Response（標準 APIResult 信封，資料在 `Data`）

### 表頭（Data）
| 欄位 | 型別 | 說明 |
|---|---|---|
| ManifestUID | GUID | 收貨單 UID |
| ManifestName | string | 收貨單名稱 |
| CustomerUID | GUID | **WMS PartyUID**（非 T2 client UID；T2 端用客戶代碼/CustomerName 對應自家 client） |
| CustomerName | string | 客戶代碼（= Party.ID，例 `0218TX`） |
| WarehouseUID / WarehouseName | GUID / string | 倉 |
| Items | array | 每 VesselManifest 一列（見下） |

### Items[]（**grain = 每 VesselManifest = 計費單位**）
| 欄位 | 型別 | 說明 |
|---|---|---|
| **`VesselManifestUID`** | GUID | ⭐ **計費 key**。開票/結算回寫(UpsertSettlement)都以此為鍵。一張發票可含多個 VesselManifestUID。 |
| **`AgingDays`** | int | ⭐ **未結算在倉天數**。= today − COALESCE(最晚結算日, 收貨日)。有結算過就只算「上次結算後到今天」；扣 Free Days 由 T2 計費時處理。 |
| ItemUID | GUID | 品項 UID |
| SKU / ItemName | string | 品項代碼 / 名稱 |
| UOM | string | 在庫單位（包裝層名，如 PALLET） |
| Onhand | int | 現況在庫量（該 VesselManifest，包裝單位數） |
| ReceivedDate | date | 收貨完成日（aging 起點，無結算時） |
| LastSettledDate | date? | 最晚一次結算日（無則 null） |
| SettledDays | int | 已結算天數累計（各結算區間 SUM） |
| SettledStorageFee | decimal? | 已結算金額累計（T2 回寫的 SettledAmount SUM；無則 null） |
| EstStartDate | date | 未結算段起算日 = COALESCE(最晚結算日, 收貨日)。**僅供顯示/aging 對齊；勿用於 storageFee 的 startDate** |
| EstEndDate | date | = today。＝storageFee 的 `endDate` |
| ContainerType | GUID | 櫃型（T2 ContainerTypes.UID） |
| ContainerSize | GUID | 櫃尺寸（T2 ContainerSizes.UID） |
| Length/Width/Height | decimal | Pallet 層尺寸（英吋） |
| LengthCM/WidthCM/HeightCM | decimal | Pallet 層尺寸（公分；storageFee 用公制） |

## 範例 Response

```json
{
  "IsComplete": true, "Code": 0, "Message": "",
  "Data": {
    "ManifestUID": "4f9a4b1e-257c-4cc1-85b0-b6b5bcca1093",
    "ManifestName": "COSU6500728910-1",
    "CustomerUID": "1959665e-b004-4118-8b82-9f81eca03582",
    "CustomerName": "0218TX",
    "WarehouseUID": "4598f8e2-4287-4841-b232-c4c710e4fbcf",
    "WarehouseName": "T2 Warhouse",
    "Items": [
      {
        "VesselManifestUID": "eb0aca14-3160-4801-a996-0401fb675b12",
        "ItemUID": "db1f3928-5b4e-4a5f-9159-b21a01a32d20",
        "SKU": "TESTSKU001", "ItemName": "TESTSKU001", "UOM": "PALLET",
        "Onhand": 42,
        "AgingDays": 13,
        "ReceivedDate": "2026-06-10",
        "LastSettledDate": null,
        "SettledDays": 0,
        "SettledStorageFee": null,
        "EstStartDate": "2026-06-10",
        "EstEndDate": "2026-06-23",
        "Length": 39.37, "Width": 39.37, "Height": 39.37,
        "LengthCM": 100.0, "WidthCM": 100.0, "HeightCM": 100.0,
        "ContainerSize": "7b428522-e774-4849-99b8-2df2111844f7",
        "ContainerType": "c5224e8b-1237-477e-8bfe-9dea9b5d5c6d"
      }
    ]
  }
}
```

## ⭐ 算費呼叫 storageFee 的參數對映（重要）

呼叫 `POST /freight/storageFee` 時：
| storageFee 參數 | 取值 |
|---|---|
| `startDate` | **`ReceivedDate`（原始收貨日，永遠用這個）** |
| `endDate` | `EstEndDate`（= today） |
| `alreadyRepaidDays` | `SettledDays`（已結算 calendar 天數累計） |
| `containerType` / `containerSize` | 同名欄位 |
| `packageInfo.length/width/height` | `LengthCM/WidthCM/HeightCM`（公制） |
| `customerUID` / `dcUID` | T2 client UID / DC |

**注意：`startDate` 一定用 `ReceivedDate`，不可用 `EstStartDate`（最晚結算日）。**
Free Day 從收貨起算「一次」，已結算幾天靠 `alreadyRepaidDays` 扣；若用最晚結算日當 start，T2 會對剩餘短區間又套一次 free day → 少算。
storageFee 回的 `price` **已含時間/free-day 概念**，總費用 = `price × Onhand`（不要再乘天數）。

實測一致性：未結算 Est = price×Onhand；結算一部分後，`已結算金額 + 剩餘 Est ≡ 整段總費用`。

## 開票流程（建議）

1. T2 取本 API → 對每個 `VesselManifestUID`：用 `Onhand`、`ReceivedDate~today`、`SettledDays`、`Container*`、尺寸(公制)呼叫 storageFee 算費（見上參數對映；Free Days 由 T2 端依 `alreadyRepaidDays` 扣）。
2. 開票後 → 呼叫 **`POST /api/Transload/UpsertSettlement`**（key=VesselManifestUID）回寫該期 SettledDate/PeriodStart/End/SettledDays/SettledAmount/SourceRef(=發票UID)。
3. 回寫後 WMS 的 `AgingDays` / `EstStartDate` 會自動從最晚結算日重新起算（不重複計費）。
4. 刪發票 → **`POST /api/Transload/VoidSettlement`**（key=SourceRef）→ 該期結算軟刪、aging 自動還原。

## ⭐ UpsertSettlement 欄位 ← 本 API 來源對映（給 T2 RD 對接用）

`POST /api/Transload/UpsertSettlement`，body 為 `{ CreatedBy, Settlements:[ ... ] }`。
每筆 `Settlements[]` 欄位來源：

| UpsertSettlement 欄位 | 必填 | 來源 | 說明 |
|---|---|---|---|
| `VesselManifestUID` | ✅ | `Items[].VesselManifestUID` | ⭐ 計費 key，直接帶 |
| `SettledDate` | ✅ | **T2 自有**（結算日 / 發票日） | 同 vm+SettledDate 視為同一筆，重打即更新（幂等） |
| `SettledDays` | – | `Items[].AgingDays` | 本期要結算的未結算天數 |
| `PeriodStart` | 選填 | `Items[].EstStartDate` | 未結算段起算日 |
| `PeriodEnd` | 選填 | `Items[].EstEndDate`（= today） | |
| `SettledAmount` | 選填 | **T2 用 storageFee 算**（見上參數對映，總費用 = price × Onhand） | WMS 不重算，只存 |
| `SourceRef` | 選填 | **T2 發票編號/識別** | VoidSettlement 以此為 key（與 InvoiceUID 並存） |
| `InvoiceUID` | 選填 | **T2 發票 UID（GUID）** | 正式關聯欄位；與 SourceRef 並存 |
| `DailyDetails[]` | 建議必帶 | **T2 開票當下的逐日明細**（見下） | Paid 段顯示以此快照為準；重打同一筆＝整批覆蓋 |
| 外層 `CreatedBy` | – | **T2 操作者帳號** | S2S 共用 token 無法識別操作者，由 T2 帶 |

> `OnhandAtSettle`（結算當下在庫量）由 **WMS 於 upsert 當下自算**，不由 T2 帶。

### DailyDetails[]（開票逐日明細快照，欄位比照 Daily Detail 頁）

一天一筆、涵蓋本次結算的計費區間（上次結算日+1 ~ SettledDate；首次＝入倉日 ~ SettledDate）。
WMS 只存不重算；之後費率改版/庫存事後修正都不影響這份歷史。

| 欄位 | 型別 | 說明 |
|---|---|---|
| `Date` | date ✅ | 該日 |
| `DayStatus` | string | `Free` / `Charge`（開票當下判定） |
| `Onhand` | int ✅ | 該日在庫（包裝單位數） |
| `UOM` | string | 如 `PALLET` |
| `Rate` | decimal | Rate/day（單位費率；free day = 0） |
| `Amount` | decimal | Daily Amt = Rate × Onhand |
| `Cost` | decimal | Cost/day（單位成本；成本無 free day） |
| `CostAmount` | decimal | Daily Cost = Cost × Onhand |
| `RunningAmount` | decimal | 段內累計金額（尾筆＝本次 SettledAmount） |
| `RunningCost` | decimal | 段內累計成本 |

### Request 範例

```json
{
  "CreatedBy": "t2-billing",
  "Settlements": [{
    "VesselManifestUID": "781523fc-9da4-4a88-80bd-eb725bb56aa7",
    "SettledDate": "2026-06-15",
    "PeriodStart": "2026-06-01", "PeriodEnd": "2026-06-15",
    "SettledDays": 15, "SettledAmount": 225.00,
    "SourceRef": "INV-2026-0615-0001",
    "InvoiceUID": "11111111-2222-3333-4444-555555555555",
    "DailyDetails": [
      { "Date": "2026-06-01", "DayStatus": "Free",   "Onhand": 45, "UOM": "PALLET",
        "Rate": 0.0, "Amount": 0.0,  "Cost": 0.05, "CostAmount": 2.25,
        "RunningAmount": 0.0,   "RunningCost": 2.25 },
      { "Date": "2026-06-11", "DayStatus": "Charge", "Onhand": 45, "UOM": "PALLET",
        "Rate": 1.0, "Amount": 45.0, "Cost": 0.05, "CostAmount": 2.25,
        "RunningAmount": 45.0,  "RunningCost": 24.75 }
    ]
  }]
}
```

### 對應的 WMS 讀取（前端 Daily Detail Paid 段）

`GET /api/Transload/GetStorageDailyEvents?manifestUID={GUID}&settleDate=` 的每個 `Products[]` 會多回 `Settled[]`
（上述快照原樣讀回 + `SettledDate` / `InvoiceUID` / `SourceRef`），且只回 `SettledDate ≤ settleDate` 且未作廢者。
`POST VoidSettlement { CreatedBy, SourceRef }` 作廢後（表頭軟刪），`Settled[]` 自動消失、aging 自動還原。

**T2 自備（非 WMS 缺漏，設計如此）**：`SettledDate`、`SourceRef`、`CreatedBy`，以及 storageFee 的 `customerUID`(T2 client UID) / `dcUID`。
本 API 給的 `CustomerName`（= Party.ID，例 `0218TX`）供 T2 對應自家 client，**不是** T2 client UID。

**回應**：每筆回 `{ VesselManifestUID, Onhand(結算當下在庫量；-1=vm 不存在), Success, Message }`，逐筆獨立（一筆失敗不擋其他）。
