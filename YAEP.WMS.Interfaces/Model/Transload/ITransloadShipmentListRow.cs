using System;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// GetShipmentList 的投影列：出貨單(WMS_BOL JOIN WMS_Manifest Type=Outbound) + 已揀出量(ShippedQty)。
    /// </summary>
    public interface ITransloadShipmentListRow
    {
        Guid UID { get; set; }
        string ID { get; set; }
        string RefNo { get; set; }
        Guid ManifestUID { get; set; }
        string Contact { get; set; }
        string ShipToCity { get; set; }
        string ShipToState { get; set; }
        string TrackingNumber { get; set; }
        string Carrier { get; set; }
        DateTime? DeliveryDate { get; set; }
        int? Status { get; set; }
        DateTime? CreatedOn { get; set; }
        Guid? PartyUID { get; set; }
        Guid? WarehouseUID { get; set; }
        string ManifestRefNo { get; set; }
        string ManifestName { get; set; }
        string ManifestNo { get; set; }
        string CreatedBy { get; set; }
        string ModifiedBy { get; set; }
        DateTime? ModifiedOn { get; set; }
        int? ShippedQty { get; set; }
        string UOM { get; set; }
        /// <summary>出貨完成時間：該單 allocated payload 的 MIN(ShipDate)；供顯示。舊單為 null。</summary>
        DateTime? ShippedDate { get; set; }
    }
}
