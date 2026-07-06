using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YAEP.Core.Party.Interfaces;
using YAEP.Identities.Interfaces;
using YAEP.Interfaces;
using YAEP.WMS.Interfaces.Model;

namespace YAEP.WMS.Interfaces
{
    public interface IOrderManager : ITraceInfiltrator, IDisposable
    {
        IActionResult<Guid?> GetLatestPackageByItem(Guid itemUID);

        IActionResult<IAllocatedResponse> Allocated(IAllocatedRequest request);
        IActionResult<ICancelReceivingResponse> CancelReceiving(ICancelReceivingRequest request);
        IActionResult<IDeallocateResponse> Deallocated(IDeallocatedRequest request);
        IActionResult<IDeleteManifestResponse> DeleteManifestByOrder(IDeleteManifestRequest request);
        IActionResult<IPickAllResponse> PickAll(IPickAllRequest request);
        IActionResult<dynamic> GetAllCurrentProeccingRequest();
        IActionResult<bool> RemoveProcessingRequestStatus(string actionkey, string requestKey);
        IActionResult<bool> AddProcessingRequestStatus(string actionkey, string requestKey);
        IActionResult<IPickItemResponse> PickItem(IPickItemRequest request);
        IActionResult<ISyncTrackingResponse> SyncTrackingNoAPI(ISyncTrackingNoRequest request);
        IActionResult<IReceivingResponse> Receiving(IReceivingRequest request);
        /// <summary>
        /// Transload 收貨：一次呼叫完成「生成 + 完成 + 建庫存」——
        /// 生成 Manifest + Manifest_Item_List + 1 BOL + 每櫃 1 Vessel(含容器屬性) + Vessel_Manifest
        /// + auto-assign WorkOrder/Pod/Payload + Ticket + AddWorkder，commit 後內部呼叫 CompleteReceivingByTransload
        /// 建 WMS_PayLoad(Stock)+WMS_Inventory。不動 production Receiving；重用既有 Repository/交易/auto-assign。
        /// </summary>
        IActionResult<ITransloadReceivingResult> ReceivingByTransload(ITransloadReceivingInput input);
        /// <summary>
        /// Transload 收貨完成（系統觸發）：解析該 manifest 的收貨 Ticket，以 IsAllPass(ActQty=EstQty) 完成
        /// （沿用 CompleteTicketData，內部 Receiving→Move 排序）→ 建 WMS_PayLoad(Stock) + WMS_Inventory + 推進狀態。
        /// 對應 ReceivingByTransload 的第二段；未來可改由工人操作完成。
        /// </summary>
        IActionResult<bool> CompleteReceivingByTransload(Guid manifestUID);
        /// <summary>Transload 作廢進貨(ManifestUID)：旁路退收貨 + DeleteManifest 軟刪；庫存被後續出貨消耗則拒絕。</summary>
        IActionResult<bool> VoidInboundByTransload(Guid manifestUID);
        /// <summary>Transload 作廢出貨(ManifestUID)：驗 Outbound → DeleteManifest cascade(void ticket + 還 onhand + 軟刪)。</summary>
        IActionResult<bool> VoidOutboundByTransload(Guid manifestUID);
        IActionResult<bool> ImportInboundData(IImportInboundParameter parameter);
        IActionResult<IRollbackTicketResponse> RollbackTicket(IRollbackTicketRequest request);
        IActionResult<IGetOnhandResponse> GetOnhand(IGetOnhandRequest request);
        IActionResult<ISyncProNoResponse> SyncProNoAPI(ISyncProNoRequest request);
        IActionResult<dynamic> ResendSynctoPBSC();
        IActionResult<ICommonResponse> ClearProductCache();
        IActionResult<ICommonResponse> ClearPackageCache();
        IActionResult<IAllocatedResponse> FutureAllocated(IAllocatedRequest request);
        IActionResult<ICheckBolExistResponse> CheckBolExist(IEnumerable<string> request);
        IActionResult<IDeallocateResponse> Deallocated(IEnumerable<IDeallocatedRequest> requests);
        IActionResult<ICommonResponse> ReloadProductPackageCache();
        IActionResult<dynamic> GetItemNo(string itemNo);
        IActionResult<IEnumerable<IProductExtendModel>> GetAllItem();
        /// <summary>
        /// Transload 收貨單唯讀明細（依櫃分組 + 每櫃 SKU/數量/Loading/Stackable）。
        /// 商業邏輯在此 Manager、DB 查詢在 TransloadReadRepository。回傳巢狀結構（dynamic）。
        /// </summary>
        IActionResult<dynamic> GetManifestDetail(string refNo);
        /// <summary>
        /// Transload 收貨單列表(Inbound)：base list + 聚合(DAL) + 客戶/倉名(DrKnowAll) + aging，回前端 Inbound 頁巢狀 dynamic。
        /// </summary>
        IActionResult<dynamic> GetTransloadInboundManifestList(IEnumerable<Guid> customerUIDs, IEnumerable<Guid> warehouseUIDs, string key);
        /// <summary>某 inbound 收貨單(RefNo)的貨出庫狀況：依出貨單(ShipOrderNo)+SKU 彙總已出件數(含 Carrier/Tracking/出貨日)。</summary>
        IActionResult<dynamic> GetManifestOutboundStatus(Guid manifestUID);
        /// <summary>結算回寫(T2→WMS)：批次以 VesselManifestUID 為 key upsert 結算歷程；每筆回 { VesselManifestUID, Onhand, Success }。</summary>
        IActionResult<dynamic> UpsertSettlements(System.Collections.Generic.IEnumerable<TransloadSettlementInput> items);
        /// <summary>作廢結算(T2 刪發票)：依 SourceRef 軟刪該發票所有結算列；回 { SourceRef, VoidedCount }。aging 自動還原。</summary>
        IActionResult<dynamic> VoidSettlement(string sourceRef);
        /// <summary>Inbound Detail「Inventory」Tab：依 manifestUID 列每 VesselManifest 的在庫/aging/結算/Pallet 尺寸(供前端算預估費)。</summary>
        IActionResult<dynamic> GetManifestInventory(Guid manifestUID);
        /// <summary>
        /// 倉儲結算 Summary(T2 storage settle 頁)：跨 manifest 每 VesselManifest 一列，以 settleDate(結算日) 為準的
        /// 在庫/AgingDays(未結算天數)/結算彙總。只列「還沒結算完」的列(結算日在庫&gt;0 或 出清但未結到出清日)。
        /// customer/warehouse 由 controller 解析(倉空=token 群組倉)；manifestUIDs 空=不過濾；settleDate 空=今天。
        /// </summary>
        IActionResult<dynamic> GetStorageSummary(IEnumerable<Guid> customerUIDs, IEnumerable<Guid> warehouseUIDs,
            IEnumerable<Guid> manifestUIDs, DateTime? settleDate);
        /// <summary>
        /// 倉儲結算 Daily Detail(T2 storage settle 頁)：以 inbound 收貨單角度，每產品(VesselManifest，前端下拉)回
        /// Daily[](計費起算日~結算日 逐日在庫) + Outbound[](出貨事件，獨立資料集由前端合併)。settleDate 空=今天。
        /// </summary>
        IActionResult<dynamic> GetStorageDailyEvents(Guid manifestUID, DateTime? settleDate);
        /// <summary>收貨原始明細(Inbound detail Tab1)：依 manifestUID 取收量資料，出清後仍顯示。</summary>
        IActionResult<dynamic> GetManifestReceivedDetail(Guid manifestUID);
        /// <summary>某料在各櫃/儲位的在庫明細（Inventory 頁主從展開）。DB 查詢在 TransloadReadRepository。</summary>
        IActionResult<dynamic> GetInventoryContainers(Guid itemUID, Guid? warehouseUID, Guid? packageUID);
        /// <summary>GetInventory 用：在庫 PayLoad 的櫃屬性列（DB 查詢在 TransloadReadRepository；controller 端聚合代表櫃）。</summary>
        IActionResult<IEnumerable<ITransloadInventoryVesselAttrRow>> GetInventoryVesselAttrs(Guid[] itemUIDs);
        /// <summary>GetInventory(以 PayLoad 為準) 用：依 (倉,料,包裝) 聚合 OnHand(Type=1/500)+Allocated(Type=2/500)。DB 查詢在 TransloadReadRepository。</summary>
        IActionResult<IEnumerable<ITransloadPayloadOnhandRow>> GetTransloadPayloadOnhand(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs);
        /// <summary>GetInventory 狀態計算用：原收量(WorkOrder_Payload 收貨工單 Type=1) 依 (倉,料,包裝) 聚合。DB 查詢在 TransloadReadRepository。</summary>
        IActionResult<IEnumerable<ITransloadReceivedRow>> GetTransloadReceivedByPackage(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs);
        /// <summary>GetInventory 狀態：依 (item,倉) 比「原收量 vs 在庫」(各換算件數)合併成 StorageStatus。回 dict key="itemUID|warehouseUID"(小寫)→狀態。</summary>
        IActionResult<System.Collections.Generic.Dictionary<string, string>> GetTransloadStorageStatus(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs);
        /// <summary>GetInventory 狀態(per package，與 detail 每櫃狀態一致)：每櫃狀態歸到其目前在庫包裝再彙總。回 dict key="itemUID|warehouseUID|packageUID"(小寫)→狀態。</summary>
        IActionResult<System.Collections.Generic.Dictionary<string, string>> GetTransloadStorageStatusByPackage(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs);
        /// <summary>庫存異動歷程：某料(+選填倉/包裝)在各櫃的收貨/出貨歷程。packageUID 帶入時只取該包裝目前在庫的櫃。DB 查詢在 TransloadReadRepository。</summary>
        IActionResult<IEnumerable<ITransloadPayloadHistoryRow>> GetPayloadHistory(Guid itemUID, Guid? warehouseUID, Guid? packageUID);
        /// <summary>主檔在 DB 的應快取筆數，供 CacheHealth 比對 Redis（DB 查詢在 TransloadReadRepository）。</summary>
        IActionResult<System.Collections.Generic.Dictionary<string, int>> GetMasterDataDbCounts();
        /// <summary>Transload 出貨單唯讀明細（實際揀出 SKU/數量）。DB 查詢在 TransloadReadRepository。</summary>
        IActionResult<dynamic> GetShipmentDetail(string refNo);
        /// <summary>Transload 出貨單列表(Outbound)：DB 查詢在 TransloadReadRepository；補客戶名/ShipTo/ShipDate。</summary>
        IActionResult<dynamic> GetShipmentList(IEnumerable<Guid> customerUIDs, IEnumerable<Guid> warehouseUIDs);
        /// <summary>出貨完成(揀貨)用：該出貨單的 WorkOrder_Payload UID 清單（DB 查詢在 TransloadReadRepository）。</summary>
        IActionResult<IEnumerable<Guid>> GetOutboundPickPayloadUIDs(string refNo);
        /// <summary>依 RefNo + Type 取 manifest 狀態(查無回 -1)。</summary>
        IActionResult<int> GetManifestStatusByRefNo(string refNo, int type);
    }
}
