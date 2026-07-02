using System;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// GetStorageDailyEvents 的收貨事件列（by vm＋日）：某日該 VesselManifest 實收量。
    /// 日期 = payload.ReceivedDate(計費基準，=COALESCE(Vessel.ArrivalDate, 收貨完成時間))，舊資料 fallback CreatedOn。
    /// </summary>
    public interface ITransloadStorageReceiptEventRow
    {
        Guid VesselManifestUID { get; set; }
        DateTime EventDate { get; set; }
        int Qty { get; set; }
    }

    /// <summary>
    /// GetStorageDailyEvents 的出貨事件列（by vm＋日＋出貨單）：獨立資料集，前端以 VesselManifestUID+Date 關聯回逐日列合併顯示。
    /// 走 VM-bridge(opl.VesselManifestUID)；日期 = opl.ShipDate(舊資料 fallback CreatedOn=配貨時間)。
    /// </summary>
    public interface ITransloadStorageShipEventRow
    {
        Guid VesselManifestUID { get; set; }
        DateTime EventDate { get; set; }
        string ShipOrderNo { get; set; }
        int Qty { get; set; }
        string Carrier { get; set; }
        string TrackingNumber { get; set; }
    }
}
