using System;
using System.Collections.Generic;
using System.Linq;
using YAEP.Data.ORM.Interfaces;
using YAEP.Interfaces;
using YAEP.Utilities;
using YAEP.WMS.Constant;
using YAEP.WMS.Constant.Enums;
using YAEP.WMS.DAL.Model;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Repository
{
    /// <summary>
    /// Transload 對外整合 API 的唯讀查詢 Repository（自訂多表 JOIN，透過 Dapper Query）。
    /// 型別參數沿用既有已註冊的 ManifestModel（只取其 handler/連線；查詢以投影 InnerModel 回傳）。
    /// </summary>
    public class TransloadReadRepository<T> : AbstractRepository<T>, ITransloadReadRepository
        where T : class
    {
        public TransloadReadRepository(IRepositoryHandler<T> handler) : base(handler)
        {
        }

        /// <summary>
        /// 主檔在 DB 的「應快取筆數」(供 CacheHealth 與 Redis 筆數對照)。
        /// 計數條件對齊各快取的載入來源(Status&gt;0)；Customer 走 party 型別由 controller 另取。
        /// </summary>
        public IActionResult<Dictionary<string, int>> GetMasterDataDbCounts()
        {
            var rs = ActionResultTemplates.Result<Dictionary<string, int>>();
            try
            {
                int Count(string sql) => this._Handler.Instance.Query<int>(sql).FirstOrDefault();
                rs.Content = new Dictionary<string, int>
                {
                    ["Product"] = Count("SELECT COUNT(*) FROM YAEP_Item WHERE Status > 0"),
                    ["Package"] = Count("SELECT COUNT(*) FROM YAEP_Package WHERE Status > 0"),
                    ["PackageUom"] = Count("SELECT COUNT(*) FROM YAEP_Package_UOM WHERE Status > 0"),
                    ["PackageVersion"] = Count("SELECT COUNT(*) FROM YAEP_Package_Version WHERE Status > 0"),
                    ["Warehouse"] = Count("SELECT COUNT(*) FROM WMS_Warehouse WHERE Status > 0"),
                    // 客戶 = 有 Customer 型別(YAEP_Party_Type.[Type]=100)關聯且 active 的 party，對齊 DrKnowAll 客戶快取來源。
                    ["Customer"] = Count(@"SELECT COUNT(DISTINCT r.PartyUID)
                        FROM YAEP_Party_Type_Relation r
                        JOIN YAEP_Party_Type t ON t.UID = r.TypeUID
                        JOIN YAEP_Party p ON p.UID = r.PartyUID
                        WHERE t.[Type] = 100 AND r.Status > 0 AND p.Status > 0"),
                };
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// 收貨單(Type=1) 依櫃(Vessel.RefNo) + SKU 的平面明細。Loading/Stackable 取自 Vessel(容器層)。
        /// 只讀正式機保證存在的欄位，不動 schema。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadManifestDetailRowModel>> GetManifestDetailRows(string refNo)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadManifestDetailRowModel>>();
            try
            {
                var query = @"
SELECT v.RefNo AS ConNo, v.SealNo, v.ArrivalDate, v.ContainerSize, v.LoadingType, v.StackableType, v.Weight, v.Volume,
       vm.StorageQty, vm.StorageUOM,
       it.ID AS SKU, it.Name AS ItemName, pl.Quantity AS Qty, pk.Name AS UOM, pl.UID AS PayloadUID,
       pl.ItemUID, pl.PackageUID,
       m.Name AS ManifestName, m.PartyUID, m.WarehouseUID, m.Description
FROM WMS_Manifest m
JOIN WMS_BOL b ON b.ManifestUID = m.UID
JOIN WMS_Vessel v ON v.BolUID = b.UID
JOIN WMS_PayLoad pl ON pl.VesselUID = v.UID AND pl.Type = 1 AND pl.Status > 0
JOIN YAEP_Item it ON it.UID = pl.ItemUID
LEFT JOIN YAEP_Package pk ON pk.UID = pl.PackageUID
LEFT JOIN WMS_Vessel_Manifest vm ON vm.VesselUID = v.UID AND vm.ItemUID = pl.ItemUID AND vm.PackageUID = pl.PackageUID AND vm.Status > 0
WHERE m.RefNo = @refNo AND m.Status > 0 AND m.Type = 1
ORDER BY v.RefNo, it.ID";
                rs.Content = this._Handler.Instance.Query<TransloadManifestDetailRowModel>(query, new { refNo = refNo });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// 收貨單列表(Inbound)：一支查詢回 base(ManifestNo/Name/Party/Warehouse/RefNo/Status) + 聚合。
        /// **Qty/UOM = 收的量**：取自收貨工單 WMS_WorkOrder_Payload(WorkOrder.Type=1 收貨工單,wo/wpl.Status&gt;0) 的 Qty 與 PackageUID 名稱
        /// (非 WMS_PayLoad 在庫——在庫會因出貨/拆包變動，收量要看收貨工單原始記錄)。
        /// 其餘聚合：櫃數 COUNT(DISTINCT Vessel)/到倉日 MIN(Vessel.ArrivalDate)/櫃號清單 Vessel.RefNo/倉名/異動者。
        /// 過濾：Type=Inbound(1)、Status&gt;0、customerUID(選填)、key(選填,比對 Manifest.Name 或任一 Vessel.RefNo)。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadManifestAggRow>> GetInboundManifestList(IEnumerable<Guid> customerUIDs, IEnumerable<Guid> warehouseUIDs, string key)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadManifestAggRow>>();
            try
            {
                var kw = string.IsNullOrWhiteSpace(key) ? null : key.Trim();
                var custList = (customerUIDs ?? Enumerable.Empty<Guid>()).ToList();
                var whList = (warehouseUIDs ?? Enumerable.Empty<Guid>()).ToList();
                var query = @"
SELECT m.UID, m.ID AS ManifestNo, m.Name AS ManifestName, m.PartyUID, m.WarehouseUID,
       w.Name AS WarehouseName, m.RefNo, m.Status,
       COUNT(DISTINCT v.UID) AS Cnt,
       (SELECT SUM(ISNULL(wpl.Qty,0))
        FROM WMS_WorkOrder wo
        JOIN WMS_WorkOrder_Payload wpl ON wpl.WorkOrderUID = wo.UID AND wpl.Status > 0
        WHERE wo.ManifestUID = m.UID AND wo.Type = 1 AND wo.Status > 0) AS Qty,
       MIN(v.ArrivalDate) AS Arr,
       STUFF((SELECT ', ' + v2.RefNo
              FROM WMS_BOL b2
              JOIN WMS_Vessel v2 ON v2.BolUID = b2.UID
              WHERE b2.ManifestUID = m.UID AND v2.RefNo IS NOT NULL AND v2.RefNo <> ''
              GROUP BY v2.RefNo
              FOR XML PATH('')), 1, 2, '') AS ConNos,
       STUFF((SELECT DISTINCT ', ' + pk3.Name
              FROM WMS_WorkOrder wo3
              JOIN WMS_WorkOrder_Payload wpl3 ON wpl3.WorkOrderUID = wo3.UID AND wpl3.Status > 0
              JOIN YAEP_Package pk3 ON pk3.UID = wpl3.PackageUID
              WHERE wo3.ManifestUID = m.UID AND wo3.Type = 1 AND wo3.Status > 0 AND pk3.Name IS NOT NULL AND pk3.Name <> ''
              FOR XML PATH('')), 1, 2, '') AS UOM,
       m.CreatedBy, m.CreatedOn, m.ModifiedBy, m.ModifiedOn
FROM WMS_Manifest m
LEFT JOIN WMS_Warehouse w ON w.UID = m.WarehouseUID
LEFT JOIN WMS_BOL b ON b.ManifestUID = m.UID
LEFT JOIN WMS_Vessel v ON v.BolUID = b.UID
WHERE m.Type = 1 AND m.Status > 0
  AND m.PartyUID IN @cust
  AND m.WarehouseUID IN @wh
  AND (@key IS NULL OR m.Name LIKE '%' + @key + '%'
       OR EXISTS (SELECT 1 FROM WMS_BOL bk JOIN WMS_Vessel vk ON vk.BolUID = bk.UID
                  WHERE bk.ManifestUID = m.UID AND vk.RefNo LIKE '%' + @key + '%'))
GROUP BY m.UID, m.ID, m.Name, m.PartyUID, m.WarehouseUID, w.Name, m.RefNo, m.Status,
         m.CreatedBy, m.CreatedOn, m.ModifiedBy, m.ModifiedOn
ORDER BY m.CreatedOn DESC";
                rs.Content = this._Handler.Instance.Query<TransloadManifestAggRow>(query, new { cust = custList, wh = whList, key = kw });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// 收貨原始明細(Inbound detail Tab1)：依 manifestUID，驅動表＝收貨工單 WMS_WorkOrder_Payload(收量)，
        /// 透過 wp.PayloadUID→PayLoad→Vessel 取櫃屬性。**出清後仍顯示**(不看在庫 Status)。Qty=收量。
        /// 與 GetManifestDetailRows(在庫，供 Outbound 來源)不同：此處不受出貨影響。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadManifestDetailRowModel>> GetManifestReceivedRows(Guid manifestUID)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadManifestDetailRowModel>>();
            try
            {
                var query = @"
SELECT v.RefNo AS ConNo, v.SealNo, v.ArrivalDate, v.ContainerSize, v.LoadingType, v.StackableType, v.Weight, v.Volume,
       vm.StorageQty, vm.StorageUOM,
       it.ID AS SKU, it.Name AS ItemName, wp.Qty AS Qty, pk.Name AS UOM, pl.UID AS PayloadUID,
       pl.ItemUID, wp.PackageUID,
       pl.Quantity AS OnhandQty, pl.ReceivedDate, pl.CreatedOn AS PayloadCreatedOn, s.MaxSettledDate AS SettledDate,
       m.Name AS ManifestName, m.PartyUID, m.WarehouseUID, m.Description
FROM WMS_Manifest m
JOIN WMS_WorkOrder wo ON wo.ManifestUID = m.UID AND wo.Type = 1 AND wo.Status > 0
JOIN WMS_WorkOrder_Payload wp ON wp.WorkOrderUID = wo.UID AND wp.Status > 0
JOIN WMS_PayLoad pl ON pl.UID = wp.PayloadUID
JOIN WMS_Vessel v ON v.UID = pl.VesselUID
JOIN YAEP_Item it ON it.UID = pl.ItemUID
LEFT JOIN YAEP_Package pk ON pk.UID = wp.PackageUID
LEFT JOIN WMS_Vessel_Manifest vm ON vm.VesselUID = pl.VesselUID AND vm.ItemUID = pl.ItemUID AND vm.PackageUID = wp.PackageUID AND vm.Status > 0
-- 該 payload 對應 VesselManifest 的最晚結算日(有值時 aging 從此起算；空表時自動 fallback ReceivedDate)。
LEFT JOIN (SELECT VesselManifestUID, MAX(SettledDate) AS MaxSettledDate
           FROM WMS_Vessel_Manifest_Settlement WHERE Status > 0
           GROUP BY VesselManifestUID) s ON s.VesselManifestUID = pl.VesselManifestUID
WHERE m.UID = @manifestUID AND m.Status > 0 AND m.Type = 1
ORDER BY v.RefNo, it.ID";
                rs.Content = this._Handler.Instance.Query<TransloadManifestDetailRowModel>(query, new { manifestUID = manifestUID });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// 某 inbound 收貨單(RefNo)的貨被出到哪些出貨單(Type=2)：依 出貨Manifest+SKU+包裝層 聚合。
        /// 只讀既有欄位；ShippedQtyPkg=-QtyAfterTX 加總(包裝單位數)；件數換算交給 BLL。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadManifestOutboundRow>> GetManifestOutboundRows(Guid manifestUID)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadManifestOutboundRow>>();
            try
            {
                // 改用 VesselManifestUID 當橋（不再 join WMS_Payload_TransactionLog、不綁 Pick type）：
                //   入庫 Manifest → 收貨行(vm) → 出貨配貨 payload(opl.VesselManifestUID = vm.UID, Type=Allocated) → WorkOrder_Payload → WorkOrder → 出貨 Manifest(Type=2)。
                // 出貨量 = SUM(opl.Quantity)（配貨量＝出貨量，WMS 不允許部分出貨/差額返還）。
                // void/退回排除：om/wp/wo 皆 Status > 0。
                // 限制：只認 allocated payload 已帶 VesselManifestUID 者(配貨流程修正後)；舊資料 VM 為 NULL 者查不到，需 backfill。
                var query = @"
SELECT om.UID AS OutManifestUID, om.RefNo AS ShipOrderNo, MIN(opl.ShipDate) AS ShipDate,
       ob.Carrier, ob.TrackingNumber,
       opl.ItemUID, it.ID AS SKU, it.Name AS ItemName, opl.PackageUID, pk.Name AS UOM,
       SUM(opl.Quantity) AS ShippedQtyPkg,
       -- 在倉天數(dwell) = ShipDate − 起算日，取該組最長；起算日 = COALESCE(來源 stock(src) 的 VesselManifest 最晚結算日, src.ReceivedDate)。
       -- src = opl 的 OriginalPayloadUID 指向的入庫 stock payload(ReceivedDate 在此)。
       MAX(DATEDIFF(DAY, COALESCE(s.MaxSettledDate, src.ReceivedDate), opl.ShipDate)) AS AgingDays
FROM WMS_Manifest m
JOIN WMS_BOL b ON b.ManifestUID = m.UID
JOIN WMS_Vessel v ON v.BolUID = b.UID
JOIN WMS_Vessel_Manifest vm ON vm.VesselUID = v.UID AND vm.Status > 0
-- 出貨配貨 payload 經 VesselManifestUID 直接回連到入庫收貨行。
JOIN WMS_PayLoad opl ON opl.VesselManifestUID = vm.UID AND opl.Type = 2
JOIN WMS_WorkOrder_Payload wp ON wp.PayloadUID = opl.UID AND wp.Status > 0
JOIN WMS_WorkOrder wo ON wo.UID = wp.WorkOrderUID AND wo.Status > 0
JOIN WMS_Manifest om ON om.UID = wo.ManifestUID AND om.Type = 2 AND om.Status > 0
LEFT JOIN WMS_BOL ob ON ob.ManifestUID = om.UID
-- src = 該配貨 payload 的來源入庫 stock(OriginalPayloadUID)，供 aging 起算(ReceivedDate)。
LEFT JOIN WMS_PayLoad src ON src.UID = opl.OriginalPayloadUID
-- 來源 stock(src) 對應 VesselManifest 的最晚結算日。
LEFT JOIN (SELECT VesselManifestUID, MAX(SettledDate) AS MaxSettledDate
           FROM WMS_Vessel_Manifest_Settlement WHERE Status > 0
           GROUP BY VesselManifestUID) s ON s.VesselManifestUID = src.VesselManifestUID
JOIN YAEP_Item it ON it.UID = opl.ItemUID
LEFT JOIN YAEP_Package pk ON pk.UID = opl.PackageUID
WHERE m.UID = @manifestUID AND m.Status > 0 AND m.Type = 1
GROUP BY opl.ItemUID, it.ID, it.Name, om.UID, om.RefNo, ob.Carrier, ob.TrackingNumber, opl.PackageUID, pk.Name
ORDER BY it.ID, om.RefNo";
                rs.Content = this._Handler.Instance.Query<TransloadManifestOutboundRow>(query, new { manifestUID = manifestUID });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// 某料在各櫃(Vessel.RefNo)/儲位(Slot.Name) 的在庫量(Type=1、Status=500、SUM&gt;0) + 收貨日
        /// (COALESCE ReceivedDate → Vessel.ArrivalDate → CreatedOn)。warehouseUID/packageUID 選填。
        /// packageUID 帶入時只算該包裝(讓明細跟列表 per-package 列一致)。只讀既有欄位。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadInventoryContainerRow>> GetInventoryContainers(Guid itemUID, Guid? warehouseUID, Guid? packageUID)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadInventoryContainerRow>>();
            try
            {
                var query = @"
SELECT v.RefNo AS Vessel, sl.Name AS Slot,
       SUM(p.Quantity) AS Qty,
       COALESCE(MIN(p.ReceivedDate), MIN(v.ArrivalDate), MIN(p.CreatedOn)) AS Received
FROM WMS_PayLoad p
LEFT JOIN WMS_Vessel v ON v.UID = p.VesselUID
LEFT JOIN WMS_Slot sl ON sl.UID = p.SlotUID
WHERE p.ItemUID = @item AND p.Type = 1 AND p.Status = 500
  AND (@wh IS NULL OR sl.WarehouseUID = @wh)
  AND (@pkg IS NULL OR p.PackageUID = @pkg)
GROUP BY v.RefNo, sl.Name, sl.WarehouseUID
HAVING SUM(p.Quantity) > 0
ORDER BY v.RefNo";
                rs.Content = this._Handler.Instance.Query<TransloadInventoryContainerRow>(query, new { item = itemUID, wh = warehouseUID, pkg = packageUID });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// GetInventory #4 區塊：所有在庫 PayLoad(Type=1、Status=500) 的櫃屬性（到倉日 COALESCE Vessel.ArrivalDate→ReceivedDate→CreatedOn）。
        /// 不過濾（controller 端依 item+倉 聚合代表櫃）。只讀既有欄位。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadInventoryVesselAttrRow>> GetInventoryVesselAttrs(Guid[] itemUIDs)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadInventoryVesselAttrRow>>();
            try
            {
                // 限縮到指定料號(原本無過濾→每次撈全庫 ~1.6 萬筆 Type=1/Status=500 payload)。
                // 空清單直接回空，不打 DB。呼叫端對 >2100 料號已分批。
                if (itemUIDs == null || itemUIDs.Length == 0)
                {
                    rs.Content = Enumerable.Empty<ITransloadInventoryVesselAttrRow>();
                    rs.Success = true;
                    return rs;
                }
                var query = @"
SELECT p.ItemUID, sl.WarehouseUID, p.PackageUID, v.RefNo,
       COALESCE(v.ArrivalDate, p.ReceivedDate, p.CreatedOn) AS Arr,
       -- aging 起算日：有結算日從最晚結算日起算，否則 ArrivalDate(實際入倉日，使用者輸入)→ReceivedDate。與 Arr(顯示)分離。
       COALESCE(s.MaxSettledDate, v.ArrivalDate, p.ReceivedDate, p.CreatedOn) AS AgingStart,
       v.LoadingType, v.StackableType, v.Weight, v.Volume
FROM WMS_PayLoad p
LEFT JOIN WMS_Vessel v ON v.UID = p.VesselUID
LEFT JOIN WMS_Slot sl ON sl.UID = p.SlotUID
LEFT JOIN (SELECT VesselManifestUID, MAX(SettledDate) AS MaxSettledDate
           FROM WMS_Vessel_Manifest_Settlement WHERE Status > 0
           GROUP BY VesselManifestUID) s ON s.VesselManifestUID = p.VesselManifestUID
WHERE p.Type = 1 AND p.Status = 500 AND p.ItemUID IN @ItemUIDs";
                rs.Content = this._Handler.Instance.Query<TransloadInventoryVesselAttrRow>(query, new { ItemUIDs = itemUIDs });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// GetInventory(以 PayLoad 為準)：依 (倉 via Slot, 料, 包裝) 聚合在庫。
        /// OnHandQty=SUM(Type=1 Stock,Status=500)、AllocatedQty=SUM(Type=2 Allocated,Status=500)，皆原生包裝單位數。
        /// 只取 OnHandQty&gt;0 的列。warehouseUID 選填；itemUIDs 空回空(不打 DB)，&gt;2100 由呼叫端分批。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadPayloadOnhandRow>> GetTransloadPayloadOnhand(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadPayloadOnhandRow>>();
            try
            {
                if (itemUIDs == null || itemUIDs.Length == 0)
                {
                    rs.Content = Enumerable.Empty<ITransloadPayloadOnhandRow>();
                    rs.Success = true;
                    return rs;
                }
                var whList = (warehouseUIDs ?? Enumerable.Empty<Guid>()).ToList();
                var query = @"
SELECT sl.WarehouseUID AS WarehouseUID, pl.ItemUID, pl.PackageUID,
       SUM(CASE WHEN pl.Type = 1 THEN pl.Quantity ELSE 0 END) AS OnHandQty,
       SUM(CASE WHEN pl.Type = 2 THEN pl.Quantity ELSE 0 END) AS AllocatedQty
FROM WMS_PayLoad pl
INNER JOIN WMS_Slot sl ON sl.UID = pl.SlotUID
WHERE pl.Status = 500 AND pl.Type IN (1, 2) AND pl.ItemUID IN @ItemUIDs
  AND sl.WarehouseUID IN @wh
GROUP BY sl.WarehouseUID, pl.ItemUID, pl.PackageUID
HAVING SUM(CASE WHEN pl.Type = 1 THEN pl.Quantity ELSE 0 END) > 0";
                rs.Content = this._Handler.Instance.Query<TransloadPayloadOnhandRow>(query, new { ItemUIDs = itemUIDs, wh = whList });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// GetInventory 狀態計算用：原收量(received) 依 (倉, 料, 包裝) 聚合。
        /// ReceivedQty=SUM(WMS_WorkOrder_Payload.Qty, 收貨工單 WorkOrder.Type=1, wo/wpl.Status&gt;0)，原生包裝單位數。
        /// 倉別取自 Manifest.WarehouseUID(收進哪個倉)。只取 ReceivedQty&gt;0；warehouseUID 選填；itemUIDs 空回空、&gt;2100 由呼叫端分批。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadReceivedRow>> GetTransloadReceivedByPackage(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadReceivedRow>>();
            try
            {
                if (itemUIDs == null || itemUIDs.Length == 0)
                {
                    rs.Content = Enumerable.Empty<ITransloadReceivedRow>();
                    rs.Success = true;
                    return rs;
                }
                var whList = (warehouseUIDs ?? Enumerable.Empty<Guid>()).ToList();
                var query = @"
SELECT m.WarehouseUID AS WarehouseUID, wpl.ItemUID, wpl.PackageUID,
       SUM(ISNULL(wpl.Qty, 0)) AS ReceivedQty
FROM WMS_WorkOrder wo
INNER JOIN WMS_Manifest m ON m.UID = wo.ManifestUID AND m.Status > 0 AND m.Type = 1
INNER JOIN WMS_WorkOrder_Payload wpl ON wpl.WorkOrderUID = wo.UID AND wpl.Status > 0
WHERE wo.Type = 1 AND wo.Status > 0 AND wpl.ItemUID IN @ItemUIDs
  AND m.WarehouseUID IN @wh
GROUP BY m.WarehouseUID, wpl.ItemUID, wpl.PackageUID
HAVING SUM(ISNULL(wpl.Qty, 0)) > 0";
                rs.Content = this._Handler.Instance.Query<TransloadReceivedRow>(query, new { ItemUIDs = itemUIDs, wh = whList });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// 列表狀態(per package)用①：依 (倉,料,櫃,目標包裝,Type) 聚合 WMS_Payload_TransactionLog 的 QtyAfterTX。
        /// 供 BLL 算每櫃狀態(收貨 1102100 加總=原收量、全部加總=淨在庫，皆換件數後比)。多料一次查；&gt;2100 由呼叫端分批。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadContainerAggRow>> GetContainerTxSums(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadContainerAggRow>>();
            try
            {
                if (itemUIDs == null || itemUIDs.Length == 0)
                {
                    rs.Content = Enumerable.Empty<ITransloadContainerAggRow>(); rs.Success = true; return rs;
                }
                var whList = (warehouseUIDs ?? Enumerable.Empty<Guid>()).ToList();
                var query = @"
SELECT ISNULL(tl.WarehouseUID, '00000000-0000-0000-0000-000000000000') AS WarehouseUID,
       tl.ItemUID, ISNULL(tl.TargetPackage, '00000000-0000-0000-0000-000000000000') AS PackageUID,
       v.RefNo AS ConNo, tl.Type, SUM(ISNULL(tl.QtyAfterTX, 0)) AS Qty
FROM WMS_Payload_TransactionLog tl
LEFT JOIN WMS_PayLoad pl ON pl.UID = tl.PayloadUID
LEFT JOIN WMS_Vessel v ON v.UID = pl.VesselUID
LEFT JOIN WMS_Slot ts ON ts.UID = tl.TargetSlotUID
LEFT JOIN WMS_Slot os ON os.UID = tl.OriginalSlotUID
WHERE tl.ItemUID IN @ItemUIDs AND v.RefNo IS NOT NULL
  AND (tl.WarehouseUID IN @wh OR ts.WarehouseUID IN @wh OR os.WarehouseUID IN @wh)
GROUP BY tl.WarehouseUID, tl.ItemUID, tl.TargetPackage, v.RefNo, tl.Type";
                rs.Content = this._Handler.Instance.Query<TransloadContainerAggRow>(query, new { ItemUIDs = itemUIDs, wh = whList });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message; rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION; rs.Success = false; rs.InnerException = ex; this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// 列表狀態(per package)用②：在庫 PayLoad(Type=1/Status=500) 依 (倉,料,包裝,櫃) — 把「櫃」對應到目前在庫包裝(只取 SUM&gt;0)。
        /// Type/Qty 帶 0/在庫量(僅供分群，狀態不用)。多料一次查；&gt;2100 由呼叫端分批。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadContainerAggRow>> GetOnhandContainerPackages(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadContainerAggRow>>();
            try
            {
                if (itemUIDs == null || itemUIDs.Length == 0)
                {
                    rs.Content = Enumerable.Empty<ITransloadContainerAggRow>(); rs.Success = true; return rs;
                }
                var whList = (warehouseUIDs ?? Enumerable.Empty<Guid>()).ToList();
                var query = @"
SELECT sl.WarehouseUID AS WarehouseUID, pl.ItemUID, pl.PackageUID, v.RefNo AS ConNo, 0 AS Type, SUM(pl.Quantity) AS Qty
FROM WMS_PayLoad pl
INNER JOIN WMS_Slot sl ON sl.UID = pl.SlotUID
INNER JOIN WMS_Vessel v ON v.UID = pl.VesselUID
WHERE pl.Type = 1 AND pl.Status = 500 AND pl.ItemUID IN @ItemUIDs AND v.RefNo IS NOT NULL
  AND sl.WarehouseUID IN @wh
GROUP BY sl.WarehouseUID, pl.ItemUID, pl.PackageUID, v.RefNo
HAVING SUM(pl.Quantity) > 0";
                rs.Content = this._Handler.Instance.Query<TransloadContainerAggRow>(query, new { ItemUIDs = itemUIDs, wh = whList });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message; rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION; rs.Success = false; rs.InnerException = ex; this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// 庫存異動歷程：某料(+選填倉)在各櫃的收貨/上架/出貨等異動(WMS_Payload_TransactionLog)，依時間排序。
        /// ConNo 取自 PayLoad→Vessel.RefNo；From/ToPackage、From/ToSlot 為名稱；Qty=QtyAfterTX(帶正負)。
        /// 倉別過濾用 TargetSlot 或 PayLoad 之 Slot 倉(選填)。只讀。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadPayloadHistoryRow>> GetPayloadHistory(Guid itemUID, Guid? warehouseUID, Guid? packageUID)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadPayloadHistoryRow>>();
            try
            {
                // packageUID 帶入時，只取「該包裝目前在庫的櫃」之歷程(與 Containers 分頁同一組櫃，避免顯示不相干櫃)。
                var query = @"
SELECT tl.CreatedOn, tl.Type, v.RefNo AS ConNo,
       op.Name AS FromPackage, tp.Name AS ToPackage, ISNULL(tl.TargetPackage, '00000000-0000-0000-0000-000000000000') AS ToPackageUID,
       os.Name AS FromSlot, ts.Name AS ToSlot,
       tl.QtyAfterTX AS Qty, tl.Description
FROM WMS_Payload_TransactionLog tl
LEFT JOIN WMS_PayLoad pl ON pl.UID = tl.PayloadUID
LEFT JOIN WMS_Vessel v ON v.UID = pl.VesselUID
LEFT JOIN YAEP_Package op ON op.UID = tl.OriginalPackage
LEFT JOIN YAEP_Package tp ON tp.UID = tl.TargetPackage
LEFT JOIN WMS_Slot os ON os.UID = tl.OriginalSlotUID
LEFT JOIN WMS_Slot ts ON ts.UID = tl.TargetSlotUID
WHERE tl.ItemUID = @item
  AND (@wh IS NULL OR tl.WarehouseUID = @wh OR ts.WarehouseUID = @wh OR os.WarehouseUID = @wh)
  AND (@pkg IS NULL OR v.RefNo IN (
        SELECT v2.RefNo FROM WMS_PayLoad pl2
        INNER JOIN WMS_Slot sl2 ON sl2.UID = pl2.SlotUID
        INNER JOIN WMS_Vessel v2 ON v2.UID = pl2.VesselUID
        WHERE pl2.ItemUID = @item AND pl2.Type = 1 AND pl2.Status = 500 AND pl2.PackageUID = @pkg
          AND (@wh IS NULL OR sl2.WarehouseUID = @wh)
        GROUP BY v2.RefNo HAVING SUM(pl2.Quantity) > 0
      ))
ORDER BY tl.CreatedOn";
                rs.Content = this._Handler.Instance.Query<TransloadPayloadHistoryRow>(query, new { item = itemUID, wh = warehouseUID, pkg = packageUID });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// 出貨單(Type=2) 實際揀出的 SKU/數量(SUM WMS_WorkOrder_Payload.Qty,Status&gt;0)，依 Manifest.RefNo。只讀。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadShipmentDetailRow>> GetShipmentDetailRows(string refNo)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadShipmentDetailRow>>();
            try
            {
                var query = @"
SELECT it.ID AS SKU, it.Name AS ItemName, SUM(wpl.Qty) AS Qty,
       -- 在倉天數(dwell) = ShipDate − 起算日，取該 SKU 最長。
       -- 起算日 = COALESCE(來源 stock(src) 的 VesselManifest 最晚結算日, src.ReceivedDate)；
       -- 有結算 → 只算最後結算後到出貨的未結算天數；無結算(空表) → fallback ReceivedDate(原行為)。
       MAX(DATEDIFF(DAY, COALESCE(s.MaxSettledDate, src.ReceivedDate), opl.ShipDate)) AS AgingDays
FROM WMS_Manifest m
JOIN WMS_WorkOrder wo ON wo.ManifestUID = m.UID
JOIN WMS_WorkOrder_Payload wpl ON wpl.WorkOrderUID = wo.UID AND wpl.Status > 0
JOIN YAEP_Item it ON it.UID = wpl.ItemUID
LEFT JOIN WMS_PayLoad opl ON opl.UID = wpl.PayloadUID
LEFT JOIN WMS_PayLoad src ON src.UID = opl.OriginalPayloadUID
-- 來源 stock(src) 對應 VesselManifest 的最晚結算日
LEFT JOIN (SELECT VesselManifestUID, MAX(SettledDate) AS MaxSettledDate
           FROM WMS_Vessel_Manifest_Settlement WHERE Status > 0
           GROUP BY VesselManifestUID) s ON s.VesselManifestUID = src.VesselManifestUID
WHERE m.RefNo = @refNo AND m.Status > 0 AND m.Type = 2
GROUP BY it.ID, it.Name
ORDER BY it.ID";
                rs.Content = this._Handler.Instance.Query<TransloadShipmentDetailRow>(query, new { refNo = refNo });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// 出貨單列表(WMS_BOL JOIN WMS_Manifest Type=Outbound 2)：TOP 500 依 CreatedOn DESC + 已揀出量
        /// (SUM WMS_WorkOrder_Payload.Qty,Status&gt;0)。customerUID/warehouseUID 選填。依賴 WMS_BOL.TrackingNumber 欄。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadShipmentListRow>> GetShipmentListRows(IEnumerable<Guid> customerUIDs, IEnumerable<Guid> warehouseUIDs)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadShipmentListRow>>();
            try
            {
                var custList = (customerUIDs ?? Enumerable.Empty<Guid>()).ToList();
                var whList = (warehouseUIDs ?? Enumerable.Empty<Guid>()).ToList();
                var sql = @"
SELECT TOP 500 b.UID, b.ID, b.RefNo, b.ManifestUID,
       b.Contact, b.ShipToCity, b.ShipToState,
       b.TrackingNumber, b.Carrier, b.DeliveryDate, b.Status, b.CreatedOn,
       m.PartyUID, m.WarehouseUID, m.RefNo AS ManifestRefNo, m.Name AS ManifestName,
       m.ID AS ManifestNo, m.CreatedBy, m.ModifiedBy, m.ModifiedOn,
       (SELECT SUM(wpl.Qty) FROM WMS_WorkOrder_Payload wpl
        JOIN WMS_WorkOrder wo ON wo.UID = wpl.WorkOrderUID
        WHERE wo.ManifestUID = m.UID AND wpl.Status > 0) AS ShippedQty,
       STUFF((SELECT DISTINCT ', ' + pk.Name
              FROM WMS_WorkOrder_Payload wpl2
              JOIN WMS_WorkOrder wo2 ON wo2.UID = wpl2.WorkOrderUID
              JOIN YAEP_Package pk ON pk.UID = wpl2.PackageUID
              WHERE wo2.ManifestUID = m.UID AND wpl2.Status > 0 AND pk.Name IS NOT NULL AND pk.Name <> ''
              FOR XML PATH('')), 1, 2, '') AS UOM,
       (SELECT MIN(pl.ShipDate)
        FROM WMS_WorkOrder_Payload wpl3
        JOIN WMS_WorkOrder wo3 ON wo3.UID = wpl3.WorkOrderUID
        JOIN WMS_PayLoad pl ON pl.UID = wpl3.PayloadUID
        WHERE wo3.ManifestUID = m.UID AND wpl3.Status > 0) AS ShippedDate
FROM WMS_BOL b INNER JOIN WMS_Manifest m ON m.UID = b.ManifestUID
WHERE m.Type = @type AND m.Status > 0
  AND m.PartyUID IN @cust
  AND m.WarehouseUID IN @wh
ORDER BY b.CreatedOn DESC";
                rs.Content = this._Handler.Instance.Query<TransloadShipmentListRow>(sql, new { type = (int)ManifestType.Outbound, cust = custList, wh = whList });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>出貨完成(揀貨)用：該出貨單(Type=2,refNo) 的 WMS_WorkOrder_Payload UID 清單。</summary>
        public IActionResult<IEnumerable<Guid>> GetOutboundPickPayloadUIDs(string refNo)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<Guid>>();
            try
            {
                var sql = @"
SELECT wpl.UID FROM WMS_WorkOrder_Payload wpl
JOIN WMS_WorkOrder wo ON wo.UID = wpl.WorkOrderUID
JOIN WMS_Manifest m ON m.UID = wo.ManifestUID
WHERE m.RefNo = @refNo AND m.Type = 2";
                rs.Content = this._Handler.Instance.Query<Guid>(sql, new { refNo = refNo });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>依 RefNo + Type 取 manifest 狀態(查無回 -1)。CompleteOutbound 重試到 500 用。</summary>
        public IActionResult<int> GetManifestStatusByRefNo(string refNo, int type)
        {
            var rs = ActionResultTemplates.Result<int>();
            try
            {
                var sql = "SELECT TOP 1 Status FROM WMS_Manifest WHERE RefNo = @refNo AND Type = @type ORDER BY CreatedOn DESC";
                var list = this._Handler.Instance.Query<int>(sql, new { refNo = refNo, type = type });
                rs.Content = (list != null && list.Any()) ? list.First() : -1;
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
                rs.Content = -1;
            }
            return rs;
        }

        /// <summary>
        /// TransloadAllocatePlanner 用：某料在指定倉可配的 onhand Stock payload 候選。
        /// 過濾 Type=Stock(1)/Status=Active(500)/Quantity&gt;0，且 Slot 為 InAndOut(100)/Out(200) 可揀；
        /// 依 WMS_Vessel.ArrivalDate FIFO(舊先、Null 排最後、同日以 PayLoad.CreatedOn)。sourcePayloadUID 有值時只回該 payload。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadAllocatableStockRow>> GetAllocatableStockPayloads(Guid warehouseUID, Guid itemUID, Guid? sourcePayloadUID)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadAllocatableStockRow>>();
            try
            {
                var query = $@"
SELECT pl.UID AS PayloadUID, pl.ItemUID, pl.Quantity, pl.PackageUID AS OriginalPackageUID,
       pl.SlotUID, pl.VesselUID, v.ArrivalDate
FROM WMS_PayLoad pl
INNER JOIN WMS_Slot ws ON ws.UID = pl.SlotUID AND ws.Status IN ({(int)SlotStatus.InAndOut}, {(int)SlotStatus.Out})
INNER JOIN WMS_Bin wb ON wb.UID = ws.BinUID AND wb.Status > 0
INNER JOIN WMS_Area wa ON wa.UID = wb.AreaUID AND wa.Status > 0
INNER JOIN WMS_Warehouse ww ON ww.UID = wa.WarehouseUID AND ww.Status > 0
LEFT JOIN WMS_Vessel v ON v.UID = pl.VesselUID AND v.Status > 0
WHERE pl.Type = {(int)PayloadType.Stock} AND pl.Status = {(int)PayloadStatus.Active} AND pl.Quantity > 0
  AND pl.ItemUID = @itemUID
  AND ww.UID = @warehouseUID
  AND (@sourcePayloadUID IS NULL OR pl.UID = @sourcePayloadUID)
ORDER BY CASE WHEN v.ArrivalDate IS NULL THEN 1 ELSE 0 END, v.ArrivalDate, pl.CreatedOn";
                rs.Content = this._Handler.Instance.Query<TransloadAllocatableStockRow>(query,
                    new { itemUID = itemUID, warehouseUID = warehouseUID, sourcePayloadUID = sourcePayloadUID });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// Inbound Detail「Inventory」Tab：依 VesselManifest(每收貨行) 列出在庫/結算/尺寸。
        /// grain = vm.UID。Onhand/最早 ReceivedDate 來自 Type=1/500 payload(by vm)；結算彙總(最晚日/天數/金額)來自結算歷程；
        /// Pallet 尺寸取該 item 包裝樹根(ParentUID IS NULL，OUTER APPLY TOP 1，避免多版本造成列爆)。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadManifestInventoryRow>> GetManifestInventoryRows(Guid manifestUID)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadManifestInventoryRow>>();
            try
            {
                var query = @"
SELECT vm.UID AS VesselManifestUID, vm.ItemUID,
       it.ID AS SKU, it.Name AS ItemName, pk.Name AS UOM,
       ISNULL(oh.Onhand, 0) AS Onhand,
       oh.MinReceivedDate AS ReceivedDate,
       v.ArrivalDate, oh.MinCreatedOn AS PayloadCreatedOn,
       s.MaxSettledDate AS LastSettledDate,
       ISNULL(s.TotalSettledDays, 0) AS SettledDays,
       s.TotalSettledAmount AS SettledStorageFee,
       rp.Length, rp.Width, rp.Height, rp.LengthCM, rp.WidthCM, rp.HeightCM,
       v.ContainerSize, v.ContainerType,
       m.Name AS ManifestName, m.PartyUID, m.WarehouseUID
FROM WMS_Manifest m
JOIN WMS_BOL b ON b.ManifestUID = m.UID
JOIN WMS_Vessel v ON v.BolUID = b.UID
JOIN WMS_Vessel_Manifest vm ON vm.VesselUID = v.UID AND vm.Status > 0
JOIN YAEP_Item it ON it.UID = vm.ItemUID
LEFT JOIN YAEP_Package pk ON pk.UID = vm.PackageUID
-- 現況在庫 + 最早 ReceivedDate(by vm)
LEFT JOIN (SELECT VesselManifestUID, SUM(Quantity) AS Onhand, MIN(ReceivedDate) AS MinReceivedDate, MIN(CreatedOn) AS MinCreatedOn
           FROM WMS_PayLoad WHERE Type = 1 AND Status = 500 GROUP BY VesselManifestUID) oh
       ON oh.VesselManifestUID = vm.UID
-- 結算彙總(by vm)：最晚結算日 / 已結算天數 / 已結算金額
LEFT JOIN (SELECT VesselManifestUID, MAX(SettledDate) AS MaxSettledDate,
                  SUM(SettledDays) AS TotalSettledDays, SUM(SettledAmount) AS TotalSettledAmount
           FROM WMS_Vessel_Manifest_Settlement WHERE Status > 0 GROUP BY VesselManifestUID) s
       ON s.VesselManifestUID = vm.UID
-- Pallet(root)層尺寸：該 item 包裝樹根(ParentUID IS NULL)；多版本取最新一筆
OUTER APPLY (SELECT TOP 1 Length, Width, Height, LengthCM, WidthCM, HeightCM
             FROM YAEP_Package WHERE ItemUID = vm.ItemUID AND ParentUID IS NULL AND Status > 0
             ORDER BY CreatedOn DESC) rp
WHERE m.UID = @manifestUID AND m.Status > 0 AND m.Type = 1
ORDER BY it.ID";
                rs.Content = this._Handler.Instance.Query<TransloadManifestInventoryRow>(query, new { manifestUID = manifestUID });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// GetStorageSummary(倉儲結算 Summary)：跨 manifest 依 VesselManifest(計費 key) 的列。
        /// grain = vm.UID。以 @settleDate(結算日，date) 為準：
        ///   RecvThru/ShipThru = 結算日(含)前累計收/出量 → BLL 回算結算日在庫(回溯用；settleDate=今天時直接用 OnhandNow)；
        ///   結算彙總只認 SettledDate ≤ @settleDate(回溯舊結算日時，其後補打的結算不干擾)；
        ///   LastShipDate = 結算日(含)前最後出貨日(出清未結判斷/可計費末日)。
        /// InQty = inbound WorkOrder_Payload 實收 SUM；出貨走 VM-bridge(opl.VesselManifestUID)。
        /// customer/warehouse/manifest 三組清單皆「空=不過濾」(權限把關由呼叫端負責；DailyEvents 以 manifestUID 單查時 cust/wh 傳 null)。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadStorageSummaryRow>> GetStorageSummaryRows(
            IEnumerable<Guid> customerUIDs, IEnumerable<Guid> warehouseUIDs, IEnumerable<Guid> manifestUIDs, DateTime settleDate)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadStorageSummaryRow>>();
            try
            {
                var custList = (customerUIDs ?? Enumerable.Empty<Guid>()).ToList();
                var whList = (warehouseUIDs ?? Enumerable.Empty<Guid>()).ToList();
                var mfList = (manifestUIDs ?? Enumerable.Empty<Guid>()).Where(x => x != Guid.Empty).Distinct().ToList();
                var custFilter = custList.Count > 0 ? "AND m.PartyUID IN @cust" : "";
                var whFilter = whList.Count > 0 ? "AND m.WarehouseUID IN @wh" : "";
                var mfFilter = mfList.Count > 0 ? "AND m.UID IN @mf" : "";
                var query = $@"
SELECT m.UID AS ManifestUID, m.ID AS ManifestNo, m.Name AS ManifestName, m.RefNo,
       m.PartyUID, m.WarehouseUID,
       vm.UID AS VesselManifestUID, vm.ItemUID,
       it.ID AS SKU, it.Name AS ItemName, pk.Name AS UOM,
       ISNULL(inq.InQty, 0) AS InQty,
       ISNULL(inq.RecvThru, 0) AS RecvThru,
       ISNULL(oh.Onhand, 0) AS OnhandNow,
       ISNULL(sh.ShipThru, 0) AS ShipThru,
       sh.LastShipDate,
       oh.MinReceivedDate AS ReceivedDate,
       v.ArrivalDate, oh.MinCreatedOn AS PayloadCreatedOn,
       s.MaxSettledDate AS LastSettledDate,
       ISNULL(s.TotalSettledDays, 0) AS SettledDays,
       s.TotalSettledAmount AS SettledStorageFee,
       rp.Length, rp.Width, rp.Height, rp.LengthCM, rp.WidthCM, rp.HeightCM,
       v.ContainerSize, v.ContainerType
FROM WMS_Manifest m
JOIN WMS_BOL b ON b.ManifestUID = m.UID
JOIN WMS_Vessel v ON v.BolUID = b.UID
JOIN WMS_Vessel_Manifest vm ON vm.VesselUID = v.UID AND vm.Status > 0
JOIN YAEP_Item it ON it.UID = vm.ItemUID
LEFT JOIN YAEP_Package pk ON pk.UID = vm.PackageUID
-- 現況在庫 + 最早 ReceivedDate(by vm)
LEFT JOIN (SELECT VesselManifestUID, SUM(Quantity) AS Onhand, MIN(ReceivedDate) AS MinReceivedDate, MIN(CreatedOn) AS MinCreatedOn
           FROM WMS_PayLoad WHERE Type = 1 AND Status = 500 GROUP BY VesselManifestUID) oh
       ON oh.VesselManifestUID = vm.UID
-- 收貨量(by vm)：inbound WorkOrder_Payload 實收；RecvThru = 結算日(含)前實收(payload.ReceivedDate 為準)
LEFT JOIN (SELECT pl.VesselManifestUID, SUM(wpl.Qty) AS InQty,
                  SUM(CASE WHEN pl.ReceivedDate < DATEADD(DAY, 1, @settleDate) THEN wpl.Qty ELSE 0 END) AS RecvThru
           FROM WMS_WorkOrder_Payload wpl
           JOIN WMS_PayLoad pl ON pl.UID = wpl.PayloadUID AND pl.Type = 1
           JOIN WMS_WorkOrder wo2 ON wo2.UID = wpl.WorkOrderUID AND wo2.Status > 0
           JOIN WMS_Manifest im ON im.UID = wo2.ManifestUID AND im.Type = 1 AND im.Status > 0
           WHERE wpl.Status > 0 AND pl.VesselManifestUID IS NOT NULL
           GROUP BY pl.VesselManifestUID) inq ON inq.VesselManifestUID = vm.UID
-- 出貨彙總(by vm，VM-bridge)：ShipThru = 結算日(含)前出量；LastShipDate = 結算日(含)前最後出貨日
LEFT JOIN (SELECT opl.VesselManifestUID,
                  SUM(CASE WHEN opl.ShipDate < DATEADD(DAY, 1, @settleDate) THEN opl.Quantity ELSE 0 END) AS ShipThru,
                  MAX(CASE WHEN opl.ShipDate < DATEADD(DAY, 1, @settleDate) THEN opl.ShipDate END) AS LastShipDate
           FROM WMS_PayLoad opl
           JOIN WMS_WorkOrder_Payload wp ON wp.PayloadUID = opl.UID AND wp.Status > 0
           JOIN WMS_WorkOrder wo ON wo.UID = wp.WorkOrderUID AND wo.Status > 0
           JOIN WMS_Manifest om ON om.UID = wo.ManifestUID AND om.Type = 2 AND om.Status > 0
           WHERE opl.Type = 2 AND opl.VesselManifestUID IS NOT NULL
           GROUP BY opl.VesselManifestUID) sh ON sh.VesselManifestUID = vm.UID
-- 結算彙總(by vm)：只認 SettledDate ≤ 結算日
LEFT JOIN (SELECT VesselManifestUID, MAX(SettledDate) AS MaxSettledDate,
                  SUM(SettledDays) AS TotalSettledDays, SUM(SettledAmount) AS TotalSettledAmount
           FROM WMS_Vessel_Manifest_Settlement
           WHERE Status > 0 AND SettledDate < DATEADD(DAY, 1, @settleDate)
           GROUP BY VesselManifestUID) s ON s.VesselManifestUID = vm.UID
-- Pallet(root)層尺寸：該 item 包裝樹根(ParentUID IS NULL)；多版本取最新一筆
OUTER APPLY (SELECT TOP 1 Length, Width, Height, LengthCM, WidthCM, HeightCM
             FROM YAEP_Package WHERE ItemUID = vm.ItemUID AND ParentUID IS NULL AND Status > 0
             ORDER BY CreatedOn DESC) rp
WHERE m.Status > 0 AND m.Type = 1
  {custFilter}
  {whFilter}
  {mfFilter}
ORDER BY m.ID, it.ID";
                rs.Content = this._Handler.Instance.Query<TransloadStorageSummaryRow>(query,
                    new { cust = custList, wh = whList, mf = mfList, settleDate = settleDate.Date });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// GetStorageDailyEvents 用：某收貨單(Type=1) 各 VesselManifest 的收貨事件(by vm＋日，SUM 實收量)。
        /// 日期 = payload.ReceivedDate(計費基準)，舊資料 null fallback payload.CreatedOn。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadStorageReceiptEventRow>> GetStorageReceiptEvents(Guid manifestUID)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadStorageReceiptEventRow>>();
            try
            {
                var query = @"
SELECT vm.UID AS VesselManifestUID,
       CAST(COALESCE(pl.ReceivedDate, pl.CreatedOn) AS date) AS EventDate,
       SUM(wpl.Qty) AS Qty
FROM WMS_Manifest m
JOIN WMS_BOL b ON b.ManifestUID = m.UID
JOIN WMS_Vessel v ON v.BolUID = b.UID
JOIN WMS_Vessel_Manifest vm ON vm.VesselUID = v.UID AND vm.Status > 0
JOIN WMS_PayLoad pl ON pl.VesselManifestUID = vm.UID AND pl.Type = 1
JOIN WMS_WorkOrder_Payload wpl ON wpl.PayloadUID = pl.UID AND wpl.Status > 0
JOIN WMS_WorkOrder wo ON wo.UID = wpl.WorkOrderUID AND wo.Status > 0 AND wo.ManifestUID = m.UID
WHERE m.UID = @manifestUID AND m.Status > 0 AND m.Type = 1
GROUP BY vm.UID, CAST(COALESCE(pl.ReceivedDate, pl.CreatedOn) AS date)
ORDER BY vm.UID, EventDate";
                rs.Content = this._Handler.Instance.Query<TransloadStorageReceiptEventRow>(query, new { manifestUID = manifestUID });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// GetStorageDailyEvents 用：某收貨單(Type=1) 各 VesselManifest 的出貨事件(by vm＋日＋出貨單)。
        /// 走 VM-bridge(opl.VesselManifestUID=vm, Type=Allocated)；日期 = opl.ShipDate(null fallback CreatedOn=配貨時間)；
        /// void 排除(wp/wo/om Status &gt; 0)。含 ShipOrderNo/Carrier/TrackingNumber 供前端關聯回逐日列顯示。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadStorageShipEventRow>> GetStorageShipEvents(Guid manifestUID)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadStorageShipEventRow>>();
            try
            {
                var query = @"
SELECT vm.UID AS VesselManifestUID,
       CAST(COALESCE(opl.ShipDate, opl.CreatedOn) AS date) AS EventDate,
       om.RefNo AS ShipOrderNo,
       SUM(opl.Quantity) AS Qty,
       ob.Carrier, ob.TrackingNumber
FROM WMS_Manifest m
JOIN WMS_BOL b ON b.ManifestUID = m.UID
JOIN WMS_Vessel v ON v.BolUID = b.UID
JOIN WMS_Vessel_Manifest vm ON vm.VesselUID = v.UID AND vm.Status > 0
JOIN WMS_PayLoad opl ON opl.VesselManifestUID = vm.UID AND opl.Type = 2
JOIN WMS_WorkOrder_Payload wp ON wp.PayloadUID = opl.UID AND wp.Status > 0
JOIN WMS_WorkOrder wo ON wo.UID = wp.WorkOrderUID AND wo.Status > 0
JOIN WMS_Manifest om ON om.UID = wo.ManifestUID AND om.Type = 2 AND om.Status > 0
LEFT JOIN WMS_BOL ob ON ob.ManifestUID = om.UID
WHERE m.UID = @manifestUID AND m.Status > 0 AND m.Type = 1
GROUP BY vm.UID, CAST(COALESCE(opl.ShipDate, opl.CreatedOn) AS date), om.RefNo, ob.Carrier, ob.TrackingNumber
ORDER BY vm.UID, EventDate, om.RefNo";
                rs.Content = this._Handler.Instance.Query<TransloadStorageShipEventRow>(query, new { manifestUID = manifestUID });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// 結算回寫 upsert(幂等鍵=VesselManifestUID+SettledDate)。一個 batch 內：驗 vm 存在 → 算當下在庫量
        /// (Type=1/Status=500 SUM Quantity) + denorm(Party/Warehouse/Item) → 有則 UPDATE、無則 INSERT(含 InvoiceUID)，
        /// 並清掉該結算既有日明細(重打=整批覆蓋)。回 OnhandAtSettle；vm 不存在回 -1。
        /// DailyDetails(開票逐日快照，T2 帶入)於表頭成功後批次寫入 WMS_Vessel_Manifest_Settlement_Detail；
        /// 明細寫入失敗回 Success=false(表頭已入帳)，重打同一筆即可補齊(幂等覆蓋)。
        /// </summary>
        public IActionResult<int> UpsertSettlement(TransloadSettlementInput item, string operatorAccount)
        {
            var rs = ActionResultTemplates.Result<int>();
            try
            {
                var query = @"
IF NOT EXISTS (SELECT 1 FROM WMS_Vessel_Manifest WHERE UID = @vm)
BEGIN
    SELECT -1 AS Onhand, CAST(NULL AS UNIQUEIDENTIFIER) AS SettlementUID;   -- vm 不存在
    RETURN;
END

DECLARE @onhand INT = (SELECT ISNULL(SUM(Quantity), 0)
                       FROM WMS_PayLoad WHERE VesselManifestUID = @vm AND Type = 1 AND Status = 500);
DECLARE @party UNIQUEIDENTIFIER, @item UNIQUEIDENTIFIER, @wh UNIQUEIDENTIFIER;
SELECT @party = vm.PartyUID, @item = vm.ItemUID, @wh = m.WarehouseUID
FROM WMS_Vessel_Manifest vm
JOIN WMS_BOL b ON b.UID = vm.BolUID
JOIN WMS_Manifest m ON m.UID = b.ManifestUID
WHERE vm.UID = @vm;

DECLARE @sid UNIQUEIDENTIFIER;
IF EXISTS (SELECT 1 FROM WMS_Vessel_Manifest_Settlement
           WHERE VesselManifestUID = @vm AND SettledDate = @settledDate AND Status > 0)
BEGIN
    SELECT TOP 1 @sid = UID FROM WMS_Vessel_Manifest_Settlement
     WHERE VesselManifestUID = @vm AND SettledDate = @settledDate AND Status > 0;
    UPDATE WMS_Vessel_Manifest_Settlement
       SET PeriodStart = @periodStart, PeriodEnd = @periodEnd, SettledDays = @settledDays,
           OnhandAtSettle = @onhand, SettledAmount = @settledAmount, SourceRef = @sourceRef,
           InvoiceUID = @invoiceUID,
           PartyUID = @party, WarehouseUID = @wh, ItemUID = @item,
           ModifiedBy = @op, ModifiedOn = GETUTCDATE()
     WHERE UID = @sid;
END
ELSE
BEGIN
    SET @sid = NEWID();
    INSERT INTO WMS_Vessel_Manifest_Settlement
        (UID, VesselManifestUID, PartyUID, WarehouseUID, ItemUID, SettledDate, PeriodStart, PeriodEnd,
         SettledDays, OnhandAtSettle, SettledAmount, SourceRef, InvoiceUID, Status, CreatedBy, CreatedOn)
    VALUES
        (@sid, @vm, @party, @wh, @item, @settledDate, @periodStart, @periodEnd,
         @settledDays, @onhand, @settledAmount, @sourceRef, @invoiceUID, 500, @op, GETUTCDATE());
END

-- 重打=整批覆蓋：清掉該結算既有日明細(硬刪；快照無版本保留需求)
DELETE FROM WMS_Vessel_Manifest_Settlement_Detail WHERE SettlementUID = @sid;

SELECT @onhand AS Onhand, @sid AS SettlementUID;";
                var head = this._Handler.Instance.Query<dynamic>(query, new
                {
                    vm = item.VesselManifestUID,
                    settledDate = item.SettledDate,
                    periodStart = item.PeriodStart,
                    periodEnd = item.PeriodEnd,
                    settledDays = item.SettledDays,
                    settledAmount = item.SettledAmount,
                    sourceRef = item.SourceRef,
                    invoiceUID = item.InvoiceUID,
                    op = operatorAccount
                }).FirstOrDefault();
                var onhand = (int)(head?.Onhand ?? -1);
                rs.Content = onhand;
                if (onhand < 0)
                {
                    rs.Success = false;
                    rs.Message = "VesselManifest not found";
                    return rs;
                }
                var sid = (Guid)head.SettlementUID;
                var details = (item.DailyDetails ?? new List<TransloadSettlementDailyDetailInput>()).Where(d => d != null).ToList();
                if (details.Count > 0)
                {
                    var ins = @"
INSERT INTO WMS_Vessel_Manifest_Settlement_Detail
    (UID, SettlementUID, VesselManifestUID, [Date], DayStatus, Onhand, UOM,
     Rate, Amount, Cost, CostAmount, RunningAmount, RunningCost, Status, CreatedBy, CreatedOn)
VALUES
    (NEWID(), @sid, @vm, @Date, @DayStatus, @Onhand, @UOM,
     @Rate, @Amount, @Cost, @CostAmount, @RunningAmount, @RunningCost, 500, @op, GETUTCDATE())";
                    this._Handler.Instance.Execute(ins, details.Select(d => new
                    {
                        sid = sid,
                        vm = item.VesselManifestUID,
                        Date = d.Date.Date,
                        DayStatus = d.DayStatus,
                        Onhand = d.Onhand,
                        UOM = d.UOM,
                        Rate = d.Rate,
                        Amount = d.Amount,
                        Cost = d.Cost,
                        CostAmount = d.CostAmount,
                        RunningAmount = d.RunningAmount,
                        RunningCost = d.RunningCost,
                        op = operatorAccount
                    }));
                }
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>
        /// GetStorageDailyEvents 用：某收貨單各 vm 的「已結算日明細」快照(開票當下存檔，Paid 段顯示來源)。
        /// join 有效表頭(Status&gt;0，SettledDate ≤ @settleDate)——Void 發票後明細自動失效；含 InvoiceUID/SourceRef/SettledDate。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadSettledDayRow>> GetStorageSettledDays(Guid manifestUID, DateTime settleDate)
        {
            var rs = ActionResultTemplates.Result<IEnumerable<ITransloadSettledDayRow>>();
            try
            {
                var query = @"
SELECT sd.VesselManifestUID, sd.[Date] AS [Date], sd.DayStatus, sd.Onhand, sd.UOM,
       sd.Rate, sd.Amount, sd.Cost, sd.CostAmount, sd.RunningAmount, sd.RunningCost,
       s.SettledDate, s.InvoiceUID, s.SourceRef
FROM WMS_Vessel_Manifest_Settlement_Detail sd
JOIN WMS_Vessel_Manifest_Settlement s ON s.UID = sd.SettlementUID
     AND s.Status > 0 AND s.SettledDate < DATEADD(DAY, 1, @settleDate)
JOIN WMS_Vessel_Manifest vm ON vm.UID = sd.VesselManifestUID AND vm.Status > 0
JOIN WMS_Vessel v ON v.UID = vm.VesselUID
JOIN WMS_BOL b ON b.UID = v.BolUID
WHERE b.ManifestUID = @manifestUID AND sd.Status > 0
ORDER BY sd.VesselManifestUID, sd.[Date]";
                rs.Content = this._Handler.Instance.Query<TransloadSettledDayRow>(query,
                    new { manifestUID = manifestUID, settleDate = settleDate.Date });
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }

        /// <summary>作廢結算(依 SourceRef 軟刪 Status=0)。回作廢列數；aging 因 Status&gt;0 過濾自動還原。</summary>
        public IActionResult<int> VoidSettlement(string sourceRef, string operatorAccount)
        {
            var rs = ActionResultTemplates.Result<int>();
            try
            {
                if (string.IsNullOrWhiteSpace(sourceRef))
                {
                    rs.Content = 0; rs.Success = false; rs.Message = "SourceRef required";
                    return rs;
                }
                var query = @"UPDATE WMS_Vessel_Manifest_Settlement
                                 SET Status = 0, ModifiedBy = @op, ModifiedOn = GETUTCDATE()
                               WHERE SourceRef = @sourceRef AND Status > 0;
                              SELECT @@ROWCOUNT AS Voided;";
                rs.Content = this._Handler.Instance.Query<int>(query, new { sourceRef = sourceRef, op = operatorAccount }).FirstOrDefault();
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Message = ex.Message;
                rs.TypeCode = FlowStatusCode.OCCUR_EXCEPTION;
                rs.Success = false;
                rs.InnerException = ex;
                this.OnExpcetion(ex);
            }
            return rs;
        }
    }
}
