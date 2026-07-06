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

    /// <summary>
    /// GetStorageDailyEvents 的已結算日明細列（開票當下快照，來自 WMS_Vessel_Manifest_Settlement_Detail）。
    /// Paid 段顯示以此為準（不用現行費率重算，歷史不漂移）；含所屬結算的 SettledDate/InvoiceUID/SourceRef。
    /// </summary>
    public interface ITransloadSettledDayRow
    {
        Guid VesselManifestUID { get; set; }
        DateTime Date { get; set; }
        string DayStatus { get; set; }
        int Onhand { get; set; }
        string UOM { get; set; }
        decimal? Rate { get; set; }
        decimal? Amount { get; set; }
        decimal? Cost { get; set; }
        decimal? CostAmount { get; set; }
        decimal? RunningAmount { get; set; }
        decimal? RunningCost { get; set; }
        DateTime SettledDate { get; set; }
        Guid? InvoiceUID { get; set; }
        string SourceRef { get; set; }
    }
}
