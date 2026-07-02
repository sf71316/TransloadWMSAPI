using System;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// GetManifestOutboundStatus 的 raw 列：某 inbound manifest 的貨被出到哪張出貨單(Manifest Type=2)的某 SKU/包裝層。
    /// 追蹤鏈：inbound Manifest→BOL→Vessel→PayLoad→TransactionLog(Type=1102400)→WorkOrder_Payload→WorkOrder→出貨 Manifest。
    /// ShippedQtyPkg = 該包裝層出貨量(包裝單位數,正值;由 -QtyAfterTX 加總)；件數換算在 BLL(配合包裝樹)。
    /// </summary>
    public interface ITransloadManifestOutboundRow
    {
        Guid OutManifestUID { get; set; }
        string ShipOrderNo { get; set; }
        DateTime? ShipDate { get; set; }
        string Carrier { get; set; }
        string TrackingNumber { get; set; }
        Guid ItemUID { get; set; }
        string SKU { get; set; }
        string ItemName { get; set; }
        Guid? PackageUID { get; set; }
        /// <summary>出貨包裝層名稱(YAEP_Package.Name；ShippedQtyPkg 即以此為單位)。</summary>
        string UOM { get; set; }
        int ShippedQtyPkg { get; set; }
        /// <summary>在倉天數(dwell) = ShipDate − 該來源收貨 payload ReceivedDate；缺資料為 null。各收貨批分別計。</summary>
        int? AgingDays { get; set; }
    }
}
