# Transload 客戶/倉庫多選下拉 — 變更記錄與雙欄位相容說明

> 目的：Dashboard / Inbound / Outbound / Inventory 四頁的 Customer / Warehouse 下拉改為「多選 (array) + 必填 + 移除 ALL」。
> 後端最終採「**雙欄位相容版**」：同一份後端可同時服務「舊單值版前端」與「新多選 array 版前端」，前端隨時 rollback / 前進都不用動後端。

最後更新：2026-06-26

---

## 一、後端（Mainproject）— 雙欄位相容版（本機已 build 0 錯、localhost:8081 生效；尚未部署 192.168.1.19:8080）

### 1. YAEP.WMS.Model/Model/Parameters/InventorySearchParameters.cs
- **新增**（保留原單值欄位 CustomerUID / WarehouseUID）：
  ```csharp
  public List<Guid> CustomerUIDs { get; set; }
  public List<Guid> WarehouseUIDs { get; set; }
  ```
- ManifestSearchParameters **不動**：沿用既有的 `CustomerList (Guid?[])` / `Warehouse (Guid?[])` array 欄位（本來就存在）。

### 2. YAEP.WMS.Interfaces/Model/Parameters/IInventorySearchParameters.cs
- 介面同步新增 `List<Guid> CustomerUIDs` / `List<Guid> WarehouseUIDs`。

### 3. YAEP.WMS.Interfaces/Repository/Transload/ITransloadReadRepository.cs
- 6 方法的 warehouse(+customer) 參數 `Guid?` → `IEnumerable<Guid>`：
  GetInboundManifestList、GetShipmentListRows、GetTransloadPayloadOnhand、
  GetTransloadReceivedByPackage、GetContainerTxSums、GetOnhandContainerPackages。
- detail 維持單值：GetInventoryContainers、GetPayloadHistory（依單筆 UID 點開，不動）。

### 4. YAEP.WMS.Interfaces/Manager/IOrderManager.cs
- 6 方法簽名改 array：GetTransloadInboundManifestList、GetShipmentList、
  GetTransloadPayloadOnhand、GetTransloadReceivedByPackage、
  GetTransloadStorageStatus、GetTransloadStorageStatusByPackage。

### 5. YAEP.WMS.DAL/Repository/TransloadReadRepository.cs
- 6 方法簽名改 array + SQL `=@cust/@wh` → `IN @cust/@wh` + 加 `custList/whList = (… ?? Empty).ToList()`。
- **額外 void 排除修正（與多選無關，但一併修）**：
  - GetShipmentListRows：WHERE 補 `m.Status > 0`（原本漏，導致出貨列表回 void）。
  - 5 支明細補 `m.Status > 0`：GetManifestDetailRows、GetManifestReceivedRows、
    GetManifestOutboundRows、GetShipmentDetailRows、GetManifestInventoryRows。
  - 未動：GetOutboundPickPayloadUIDs（揀貨用，非明細）。

### 6. YAEP.WMS.BLL/Manager/ManifestManager.Transload.cs
- 6 方法簽名改 array + 8 處內部 DAL 呼叫改傳 array 變數（warehouseUIDs）。

### 7. YAEP.WMS.API/Controllers/TransloadController.cs（相容核心）
- **新增 helper `GetAllowedCustomerUIDs()`**：token 群組(getGroupsByUser)內所有產品對應的合法客戶 UID 集合（null=無群組）。
- **新增 helper `TryResolveTransloadFilter(customerUIDs, warehouseUIDs, out resolvedCust, out resolvedWh, out error)`**：
  - customer：有帶 → 與群組客戶取交集(擋越權)；**未帶(舊版 ALL) → 用群組全部客戶**。
  - warehouse：有帶 → 用指定；**未帶(舊版 ALL) → 用所有倉 DrKnowAll.GetWarehouse()（等於不過濾）**。
  - **不強制必填**（必填由新版前端 UI 把關）；customer 交集後全空才擋下。
- **3 支 action 改「合併單值 + array 欄位」**：
  - GetManifestList：合併 `CustomerList`(array)+`Customer`(單值)、`Warehouse`(array)+`WarehouseUID`(單值)。
  - GetShipmentList / GetInventory：合併 `CustomerUIDs`+`CustomerUID`、`WarehouseUIDs`+`WarehouseUID`。
  - 都呼叫 TryResolveTransloadFilter，用 resolvedCust / resolvedWh。
  - GetInventory：customerItemUIDs 用 custSet(resolvedCust)、payloadOnhand/storageStatus 用 whList(resolvedWh)。
- **CORS**：`[EnableCors(origins:"*", …, SupportsCredentials = false)]`（由 true 改 false，解跨機 RD 的 CORS preflight 問題；前端只用 Bearer token、不需 credentials）。
  - ⚠️ 目前只改了 TransloadController 一支；其他 controller 仍 `SupportsCredentials = true`，若跨機呼叫到它們仍會被 CORS 擋。

### 部署
- 改動全在這 5 個 DLL：`YAEP.WMS.API / BLL / DAL / Model / Interfaces`。部署到目標站台 bin + recycle app pool。

---

## 二、前端（TransloadT2/Frontend）— 多選改動（SVN 管理；revert 會清掉）

> 後端雙欄位相容，所以前端 revert 回舊單值版後仍可正常運作（不需要這些前端改動）。以下僅供「多選版要回來時」重做對照。

- `components/AutoSelect.js`：多選 chips 樣式（nowrap + overflow hidden + limitTags=1 + endAdornment zIndex）。
- `components/CustomerSelect.js`：新增 `multiple` prop（預設 false，保留單選給 Billing/Quotes/Quotations 等）。
- `components/FilterBar.js`：`type:'customer'` 改多選、`type:'select'` 加 `f.multiple` 分支、import AutoSelect。
- `pages/Inbound.js`：state→`[]`、載入預設第1筆、reload 必填擋查+array(三方合併含 RD 的 finishCreated/Snackbar，early return 用 `Promise.resolve([])`)、filteredRows 改 `.some()`、fields `required+multiple`。
- `pages/Outbound.js`：同 Inbound（state/載入/reload/filteredRows/fields）。
- `pages/Inventory.js`：state→`[]`、預設第1筆、runSearch array、portal customer=`[portalCustomerUID]`、detail 改用 `row.WarehouseUID`、fields。
- `pages/Dashboard.js`：warehouse 預設第1筆（移除 T2 優先）。
- `api/dashboard.js`：自動 `getCustomers()` 帶群組全部 customer UID；**Max Days On Hand 改用 onHandRows 的 `AgingDaysMax`**（原本誤用 manifests.AgingDays → 永遠 0）。
- `api/inbound.js`：listManifests 傳 `CustomerList`/`Warehouse`。
- `api/outbound.js`：listOutbounds 傳 `CustomerUIDs`/`WarehouseUIDs`。
- `api/inventory.js`：getInventory 傳 array；getItemAvailability 加 `warehouseUID` 參數。

---

## 三、行為對照（雙欄位相容版後端）

| 前端送的 | 後端解析 |
|---|---|
| 舊版單值 `Customer="x"` / `CustomerUID="x"` | 併入 → 與群組交集 |
| 舊版 ALL `Customer=null` 等 | 視為空 → **用群組全部客戶**（回退舊「查全部」）|
| 舊版 `WarehouseUID=null`(ALL) | 視為空 → **用所有倉**（不過濾）|
| 新版 array `CustomerList=[...]` / `CustomerUIDs=[...]` | 與群組交集（越權過濾）|
| 新版 array `Warehouse=[...]` / `WarehouseUIDs=[...]` | 用指定倉 |

實測（localhost:8081）：舊單值 / 舊 null(ALL) / 新 array 三種格式 GetManifestList 都正常回資料。

---

## 四、若要把後端「改回純單值版」（通常不需要，相容版已涵蓋）
反向上述後端 1~6（array → Guid?、IN → `(@x IS NULL OR =@x)`），並移除 Controller 兩個 helper、3 action 改回讀單值。
但因相容版舊前端也能用，**建議直接保留相容版**，不要改回。
（void 排除修正 第 5 點建議保留，與版本無關。）
