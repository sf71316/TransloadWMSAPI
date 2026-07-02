# Transload 出貨追溯改用 VesselManifestUID 橋（GetManifestOutboundRows）變更記錄

日期：2026-06-30　範圍：Inbound detail「出貨狀況」分頁（`GetManifestOutboundRows`）+ 配貨流程補欄 + 歷史 backfill。

## 背景與動機

「出貨狀況」原本靠 `WMS_Payload_TransactionLog.Type = 1102400` 當橋把入庫貨連到出貨單。問題：
1. **綁死單一 Pick type**（1102400=Web Pick All），漏了 1103400(包裝站)/1104400(外部服務)，未來 App Pick 還會再漏。
2. 原查詢**沒有 void 過濾**，會把作廢/重建的舊出貨單算進去（實測某 manifest 高估 92%）。

決議：改用 **VesselManifestUID 當橋**，type-independent、不依賴 TransactionLog。前提是 allocated payload 要帶正確的入庫 VesselManifestUID——而這原本是壞的（見下）。

## 一、配貨流程補 VesselManifestUID（程式，必要前提）

**問題**：配貨重建 allocated payload(Type=2) 時漏抄 `VesselManifestUID`，導致它變 NULL（VesselUID 有抄、VM 沒抄）。鏈路：stock(VM✓) → TemporaryOnhand(VM✓) → onhand entity(掉) → 新建 Allocated(NULL)。

**修正（2 檔）**：
- `YAEP.WMS.BLL/.../Executor/FullAllocatedTemporaryOnhandExecutor.cs` 的 `PayloadConverttoOnhandEntity`：補 `onhand.VesselManifestUID = payloadModel.VesselManifestUID ?? Guid.Empty;`（onhand entity 是 `LocationItemInnerViewModel`，VM 欄為非空 `Guid`，故無值回填 `Guid.Empty`）。
- `YAEP.WMS.BLL/.../Executor/FullAllocatedExecutor.cs`：建 Type=2 的 **6 處**（`GetAllcoateExecuteResult` + `GetAllcoateFunc` 各 3 分支：同包裝/異包同版/異版），於 `_clone.VesselUID = _pl.VesselUID;` 後補 `_clone.VesselManifestUID = _pl.VesselManifestUID == Guid.Empty ? (Guid?)null : _pl.VesselManifestUID;`（`Guid.Empty` 還原成 NULL，保留無 VM 來源的語意）。

> 註：`AllocateExecutor`(非 Full 版) 是 `_pl.Clone()` 且來源從 DB `SELECT *` 載入，VM 本就承襲，未動。
> 註：另一條 `ManifestManager.Order.Outbound.cs:408` + `ExternalOutbound*AutoAssignAgent`(自建 vitem) 是 WMS 標準/外部出貨路徑，刻意把 allocated 的 VM 設為**出貨端** vitem——屬核心共用邏輯，未動（爆炸半徑大）。故全庫多數既有 allocated 的 VM 指出貨，與本 Transload 用途無關。

實測：修正後新出貨(OB-Test-0626-4/0630/0630-2…)的 allocated payload VM 正確 = 來源入庫 VM，與 VesselUID 一致。

## 二、GetManifestOutboundRows 改寫（程式）

`YAEP.WMS.DAL/Repository/TransloadReadRepository.cs` `GetManifestOutboundRows`：

- **橋**：`入庫Manifest → BOL → Vessel → Vessel_Manifest(vm) → WMS_PayLoad opl (opl.VesselManifestUID = vm.UID AND opl.Type=2) → WMS_WorkOrder_Payload wp → WMS_WorkOrder wo → 出貨Manifest om(Type=2)`。**不再 join `WMS_Payload_TransactionLog`、不綁任何 type。**
- **出貨量**：`SUM(opl.Quantity)`（配貨量＝出貨量；WMS 不允許部分出貨/差額返還）。
- **void/退回排除**：`vm.Status>0`、`wp.Status>0`、`wo.Status>0`、`om.Status>0`（新查詢內建，修掉原本沒過濾 void 的問題）。
- **aging**：仍由 `opl.OriginalPayloadUID → 來源 stock(src)` 取 `ReceivedDate` / 結算日。

**限制**：只認 allocated payload 已帶 VesselManifestUID 者；部署前舊資料需 backfill（見三）。

## 三、歷史資料 backfill（資料）

腳本：`docs/上線_Backfill_PayloadVesselManifestUID.sql`（幂等、dry-run 預設 ROLLBACK、倉別參數化）。

- 兩段式：Step1 stock 缺 VM ← 入庫 WorkOrder_Payload（即使 stock 自己掉了，入庫工單仍帶正確 VM）；Step2 allocated 缺 VM ← 來源 stock。
- **staging 實測覆蓋率 100%**：stock 103/103、allocated 58/58、殘留 0。
- 只填 NULL/Empty，不覆寫既有「指出貨」的 VM。
- **staging 已執行(COMMIT)**；正式機未跑，執行前先備份 + 確認 `@wh` + dry-run。

## 驗證（staging，全通過）

- Test1 主線全鏈：出貨狀況 tab(IB-Test-0626) 回 OB-Test-0626-4 qty10/aging0 ✓
- Test2 配貨回歸：新出貨 allocated VM 正確帶入(OB-Test-0630/-2) ✓
- Test3 void 排除：作廢單(OB-Test-0630-2)不顯示 ✓
- Test4 多 SKU：OB-3=IBITEM / OB-4=IBITEM03 不串行 ✓
- backfill 後：歷史 OB-Test-0626 浮現、作廢 -2/--3 仍正確排除、數量帳一致(40收→20在庫→20出) ✓

## 尚未處理 / 注意

- 程式改動**尚未部署 192.168.1.19/正式機**（僅本機 build 0 錯 + staging 資料驗證）。
- 正式機若要顯示歷史出貨，需跑 backfill 腳本。
- 全 WMS 共用的 `AllocateExecutor`/`ExternalOutbound` 路徑未動；若未來那些路徑的 Transload 出貨也要追溯，需另評估。
