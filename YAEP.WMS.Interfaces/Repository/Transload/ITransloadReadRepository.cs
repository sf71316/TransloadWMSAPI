using System;
using System.Collections.Generic;
using YAEP.Interfaces;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// Transload 對外整合 API 的唯讀查詢 Repository（自訂多表 JOIN）。
    /// 集中收貨/出貨/庫存等明細查詢，與 TransloadController(facade) 對應。
    /// </summary>
    public interface ITransloadReadRepository
    {
        /// <summary>
        /// 收貨單(Manifest Type=1) 各櫃(Vessel) + 各 SKU 的平面明細列，供 GetManifestDetail 分組。
        /// </summary>
        IActionResult<IEnumerable<ITransloadManifestDetailRowModel>> GetManifestDetailRows(string refNo);

        /// <summary>主檔在 DB 的應快取筆數（Product/Package/PackageUom/PackageVersion/Warehouse），供 CacheHealth 比對 Redis。</summary>
        IActionResult<Dictionary<string, int>> GetMasterDataDbCounts();

        /// <summary>
        /// 收貨單列表(Inbound)：一支查詢回 base 欄位 + 聚合(櫃數/總量 Type=1 PayLoad/到倉日/櫃號清單/倉名/異動者)，
        /// 過濾固定 Type=Inbound、Status&gt;0，並依 customerUID(選填)、warehouseUID(選填) 與 key(選填,比對 Manifest.Name 或 Vessel.RefNo)。
        /// </summary>
        IActionResult<IEnumerable<ITransloadManifestAggRow>> GetInboundManifestList(IEnumerable<Guid> customerUIDs, IEnumerable<Guid> warehouseUIDs, string key);

        /// <summary>
        /// 某 inbound 收貨單(RefNo)的貨被出到哪些出貨單：raw 列(依 出貨Manifest+SKU+包裝層 聚合)。
        /// 追蹤鏈 inbound→BOL→Vessel→PayLoad→TransactionLog(1102400)→WorkOrder_Payload→WorkOrder→出貨Manifest(Type=2)。
        /// ShippedQtyPkg=該包裝層出貨量(包裝單位數，-QtyAfterTX 加總)；件數換算在 BLL。
        /// </summary>
        IActionResult<IEnumerable<ITransloadManifestOutboundRow>> GetManifestOutboundRows(Guid manifestUID);

        /// <summary>
        /// 收貨原始明細(Inbound detail Tab1)：依 manifestUID，從收貨工單(WorkOrder_Payload 收量)取櫃/SKU；出清後仍顯示。
        /// 與 GetManifestDetailRows(在庫，供 Outbound 來源選取)語意不同。
        /// </summary>
        IActionResult<IEnumerable<ITransloadManifestDetailRowModel>> GetManifestReceivedRows(Guid manifestUID);

        /// <summary>
        /// 某料(itemUID) 在各櫃(Vessel)/儲位(Slot) 的在庫明細（Type=1、Status=500 Active Stock；SUM&gt;0）。warehouseUID 選填。
        /// </summary>
        IActionResult<IEnumerable<ITransloadInventoryContainerRow>> GetInventoryContainers(Guid itemUID, Guid? warehouseUID, Guid? packageUID);

        /// <summary>
        /// GetInventory 用：指定料號(itemUIDs)在庫 PayLoad(Type=1、Status=500) 的櫃屬性列（ItemUID/WarehouseUID/RefNo/到倉日/Loading/Stackable/Weight/Volume）。
        /// 供 controller 依 item+倉 聚合代表櫃。itemUIDs 限縮避免全表掃描；&gt;2100 由呼叫端分批。
        /// </summary>
        IActionResult<IEnumerable<ITransloadInventoryVesselAttrRow>> GetInventoryVesselAttrs(Guid[] itemUIDs);

        /// <summary>
        /// GetInventory(以 PayLoad 為準) 用：指定料號在庫聚合，依 (WarehouseUID, ItemUID, PackageUID)。
        /// OnHandQty=SUM(WMS_PayLoad.Quantity, Type=1 Stock, Status=500)；AllocatedQty=SUM(Type=2 Allocated, Status=500)。
        /// 皆原生包裝單位數(非件數)。WarehouseUID 取自 Slot；warehouseUID 選填；itemUIDs &gt;2100 由呼叫端分批。
        /// </summary>
        IActionResult<IEnumerable<ITransloadPayloadOnhandRow>> GetTransloadPayloadOnhand(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs);

        /// <summary>
        /// GetInventory 狀態計算用：原收量(received) 依 (倉, 料, 包裝) 聚合。
        /// ReceivedQty=SUM(WMS_WorkOrder_Payload.Qty, 收貨工單 WorkOrder.Type=1, Status&gt;0)，原生包裝單位數。倉別取自 Manifest。
        /// </summary>
        IActionResult<IEnumerable<ITransloadReceivedRow>> GetTransloadReceivedByPackage(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs);

        /// <summary>
        /// 庫存異動歷程：某料(+選填倉)在各櫃的收貨/上架/出貨等異動(WMS_Payload_TransactionLog)，依時間排序。
        /// </summary>
        IActionResult<IEnumerable<ITransloadPayloadHistoryRow>> GetPayloadHistory(Guid itemUID, Guid? warehouseUID, Guid? packageUID);

        /// <summary>列表狀態(per package)①：TransactionLog 依 (倉,料,櫃,目標包裝,Type) 聚合 QtyAfterTX，供算每櫃狀態。</summary>
        IActionResult<IEnumerable<ITransloadContainerAggRow>> GetContainerTxSums(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs);

        /// <summary>列表狀態(per package)②：在庫 PayLoad 依 (倉,料,包裝,櫃)，把櫃對應到目前在庫包裝。</summary>
        IActionResult<IEnumerable<ITransloadContainerAggRow>> GetOnhandContainerPackages(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs);

        /// <summary>
        /// 出貨單(Manifest Type=2) 實際揀出的 SKU/數量明細（WMS_WorkOrder_Payload Status&gt;0），依 Manifest.RefNo。
        /// </summary>
        IActionResult<IEnumerable<ITransloadShipmentDetailRow>> GetShipmentDetailRows(string refNo);

        /// <summary>
        /// 出貨單列表(WMS_BOL JOIN WMS_Manifest Type=Outbound)：TOP 500 + 已揀出量。customerUID/warehouseUID 選填。
        /// </summary>
        IActionResult<IEnumerable<ITransloadShipmentListRow>> GetShipmentListRows(IEnumerable<Guid> customerUIDs, IEnumerable<Guid> warehouseUIDs);

        /// <summary>出貨完成(揀貨)用：該出貨單(Type=2,refNo) 的 WMS_WorkOrder_Payload UID 清單。</summary>
        IActionResult<IEnumerable<Guid>> GetOutboundPickPayloadUIDs(string refNo);

        /// <summary>依 RefNo + Type 取 manifest 狀態(查無回 -1)。</summary>
        IActionResult<int> GetManifestStatusByRefNo(string refNo, int type);

        /// <summary>
        /// TransloadAllocatePlanner 用：某料(itemUID) 在指定倉可配的 onhand Stock payload 候選
        /// (Type=Stock、Status=Active、Quantity&gt;0、Slot 為 Out/InAndOut)，依 WMS_Vessel.ArrivalDate FIFO 排序(舊先、Null 最後)。
        /// sourcePayloadUID 有值時只回該 payload(指定來源出貨)。
        /// </summary>
        IActionResult<IEnumerable<ITransloadAllocatableStockRow>> GetAllocatableStockPayloads(Guid warehouseUID, Guid itemUID, Guid? sourcePayloadUID);

        /// <summary>
        /// Inbound Detail「Inventory」Tab：某收貨單(Type=1) 依 VesselManifest(每收貨行/計費 key) 的列。
        /// 含現況在庫(by vm)、最早 ReceivedDate、結算彙總(最晚結算日/已結算天數/已結算金額)、Pallet 層尺寸。
        /// </summary>
        IActionResult<IEnumerable<ITransloadManifestInventoryRow>> GetManifestInventoryRows(Guid manifestUID);

        /// <summary>
        /// GetStorageSummary(倉儲結算 Summary)：跨 manifest 依 VesselManifest(計費 key) 的列。
        /// 含現況在庫、結算日(含)前累計收/出量與最後出貨日(BLL 回算結算日在庫/出清未結判斷)、
        /// 結算彙總(只認 SettledDate ≤ settleDate)、原始收貨量、Pallet 層尺寸/櫃屬性。
        /// customer/warehouse 必帶(呼叫端已解析)；manifestUIDs 空=不過濾。
        /// </summary>
        IActionResult<IEnumerable<ITransloadStorageSummaryRow>> GetStorageSummaryRows(
            IEnumerable<Guid> customerUIDs, IEnumerable<Guid> warehouseUIDs, IEnumerable<Guid> manifestUIDs, DateTime settleDate);

        /// <summary>GetStorageDailyEvents 用：某收貨單各 vm 的收貨事件(by vm＋日，SUM 實收量；日期=payload.ReceivedDate fallback CreatedOn)。</summary>
        IActionResult<IEnumerable<ITransloadStorageReceiptEventRow>> GetStorageReceiptEvents(Guid manifestUID);

        /// <summary>GetStorageDailyEvents 用：某收貨單各 vm 的出貨事件(by vm＋日＋出貨單；VM-bridge；含 Carrier/Tracking)。</summary>
        IActionResult<IEnumerable<ITransloadStorageShipEventRow>> GetStorageShipEvents(Guid manifestUID);

        /// <summary>
        /// 結算回寫(T2→WMS)：以 (VesselManifestUID, SettledDate) 為幂等鍵 upsert 一筆結算歷程(含 InvoiceUID)，
        /// 並把 DailyDetails(開票逐日快照)整批覆蓋寫入明細表。WMS 當下計算 OnhandAtSettle 並 denorm
        /// Party/Warehouse/Item；金額由 T2 帶。回傳該 vm 當下在庫量(OnhandAtSettle)；vm 不存在回 -1。
        /// </summary>
        IActionResult<int> UpsertSettlement(TransloadSettlementInput item, string operatorAccount);

        /// <summary>GetStorageDailyEvents 用：某收貨單各 vm 的已結算日明細快照(Paid 段顯示來源；join 有效表頭、SettledDate ≤ settleDate)。</summary>
        IActionResult<IEnumerable<ITransloadSettledDayRow>> GetStorageSettledDays(Guid manifestUID, DateTime settleDate);

        /// <summary>
        /// 作廢結算(T2 刪發票)：依 SourceRef 把該發票的所有有效結算列 Status=0(軟刪)。
        /// 因 aging 查詢皆帶 Status&gt;0，作廢後相關 vm 的 aging 自動退回上一次有效結算/ReceivedDate。回作廢列數。
        /// </summary>
        IActionResult<int> VoidSettlement(string sourceRef, string operatorAccount);
    }
}
