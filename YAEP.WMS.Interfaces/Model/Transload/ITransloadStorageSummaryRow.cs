using System;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// GetStorageSummary(跨 manifest 倉儲結算清單) 的每列（grain = 每 VesselManifest = 計費 key）。
    /// 在庫/出貨量均為「事件累計」欄位：BLL 依 settleDate 回算結算日在庫(OnhandAtSettle = RecvThru − ShipThru)；
    /// settleDate ≥ 今天時直接用 OnhandNow(含調整，最精確)。費用(Rate/Amt/Free Days)由 T2 端計算，WMS 不提供。
    /// </summary>
    public interface ITransloadStorageSummaryRow
    {
        // --- Manifest 層(同 manifest 重複) ---
        Guid ManifestUID { get; set; }
        /// <summary>收貨單號(WMS_Manifest.ID，如 T2-xxx-IB-26xxxxxxx)。</summary>
        string ManifestNo { get; set; }
        string ManifestName { get; set; }
        string RefNo { get; set; }
        Guid PartyUID { get; set; }
        Guid WarehouseUID { get; set; }
        // --- VesselManifest / Item ---
        Guid VesselManifestUID { get; set; }
        Guid ItemUID { get; set; }
        string SKU { get; set; }
        string ItemName { get; set; }
        string UOM { get; set; }
        /// <summary>原始收貨量(inbound WorkOrder_Payload 實收 SUM，包裝單位數)。</summary>
        int InQty { get; set; }
        /// <summary>現況在庫量(Type=1/Status=500 SUM Quantity)。</summary>
        int OnhandNow { get; set; }
        /// <summary>結算日(含)前累計實收量(payload.ReceivedDate ≤ settleDate)。</summary>
        int RecvThru { get; set; }
        /// <summary>結算日(含)前累計出貨量(VM-bridge，opl.ShipDate ≤ settleDate)。</summary>
        int ShipThru { get; set; }
        /// <summary>結算日(含)前最後出貨日(出清未結判斷/可計費末日)。</summary>
        DateTime? LastShipDate { get; set; }
        // --- aging 起算日鏈(對齊 GetManifestInventory) ---
        DateTime? ReceivedDate { get; set; }
        DateTime? ArrivalDate { get; set; }
        DateTime? PayloadCreatedOn { get; set; }
        // --- 結算彙總(只認 SettledDate ≤ settleDate) ---
        DateTime? LastSettledDate { get; set; }
        int SettledDays { get; set; }
        decimal? SettledStorageFee { get; set; }
        // --- Pallet(root)層尺寸(供 T2 算價；英吋 + 公分) ---
        decimal? Length { get; set; }
        decimal? Width { get; set; }
        decimal? Height { get; set; }
        decimal? LengthCM { get; set; }
        decimal? WidthCM { get; set; }
        decimal? HeightCM { get; set; }
        // --- 櫃屬性(T2 lookups UID) ---
        Guid? ContainerSize { get; set; }
        Guid? ContainerType { get; set; }
    }
}
