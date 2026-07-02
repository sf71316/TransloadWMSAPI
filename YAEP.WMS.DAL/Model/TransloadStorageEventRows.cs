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
}
