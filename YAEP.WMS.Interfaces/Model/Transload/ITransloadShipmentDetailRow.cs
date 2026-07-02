namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// GetShipmentDetail 的投影列：該出貨單(Manifest Type=2) 實際揀出的每筆 SKU/數量。
    /// </summary>
    public interface ITransloadShipmentDetailRow
    {
        string SKU { get; set; }
        string ItemName { get; set; }
        int Qty { get; set; }
        /// <summary>在倉天數(dwell) = ShipDate − 來源收貨 ReceivedDate，取該 SKU 最長；缺資料為 null。</summary>
        int? AgingDays { get; set; }
    }
}
