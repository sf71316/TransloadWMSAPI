using System;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Model
{
    /// <summary>
    /// GetManifestOutboundStatus 的 Dapper 投影列（對映 SELECT 結果，非實體資料表）。
    /// </summary>
    internal class TransloadManifestOutboundRow : ITransloadManifestOutboundRow
    {
        public Guid OutManifestUID { get; set; }
        public string ShipOrderNo { get; set; }
        public DateTime? ShipDate { get; set; }
        public string Carrier { get; set; }
        public string TrackingNumber { get; set; }
        public Guid ItemUID { get; set; }
        public string SKU { get; set; }
        public string ItemName { get; set; }
        public Guid? PackageUID { get; set; }
        public string UOM { get; set; }
        public int ShippedQtyPkg { get; set; }
        public int? AgingDays { get; set; }
    }
}
