using System;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Model
{
    /// <summary>GetStorageReceiptEvents 的 Dapper 投影列（by vm＋日）。</summary>
    internal class TransloadStorageReceiptEventRow : ITransloadStorageReceiptEventRow
    {
        public Guid VesselManifestUID { get; set; }
        public DateTime EventDate { get; set; }
        public int Qty { get; set; }
    }

    /// <summary>GetStorageShipEvents 的 Dapper 投影列（by vm＋日＋出貨單）。</summary>
    internal class TransloadStorageShipEventRow : ITransloadStorageShipEventRow
    {
        public Guid VesselManifestUID { get; set; }
        public DateTime EventDate { get; set; }
        public string ShipOrderNo { get; set; }
        public int Qty { get; set; }
        public string Carrier { get; set; }
        public string TrackingNumber { get; set; }
    }

    /// <summary>GetStorageSettledDays 的 Dapper 投影列（結算日明細快照 + 所屬結算資訊）。</summary>
    internal class TransloadSettledDayRow : ITransloadSettledDayRow
    {
        public Guid VesselManifestUID { get; set; }
        public DateTime Date { get; set; }
        public string DayStatus { get; set; }
        public int Onhand { get; set; }
        public string UOM { get; set; }
        public decimal? Rate { get; set; }
        public decimal? Amount { get; set; }
        public decimal? Cost { get; set; }
        public decimal? CostAmount { get; set; }
        public decimal? RunningAmount { get; set; }
        public decimal? RunningCost { get; set; }
        public DateTime SettledDate { get; set; }
        public Guid? InvoiceUID { get; set; }
        public string SourceRef { get; set; }
    }
}
