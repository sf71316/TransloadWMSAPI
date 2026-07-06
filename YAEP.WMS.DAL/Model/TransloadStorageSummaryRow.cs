using System;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Model
{
    /// <summary>GetStorageSummaryRows 的 Dapper 投影列（per VesselManifest）。</summary>
    internal class TransloadStorageSummaryRow : ITransloadStorageSummaryRow
    {
        public Guid ManifestUID { get; set; }
        public string ManifestNo { get; set; }
        public string ManifestName { get; set; }
        public string RefNo { get; set; }
        public Guid PartyUID { get; set; }
        public Guid WarehouseUID { get; set; }
        public Guid VesselManifestUID { get; set; }
        public Guid ItemUID { get; set; }
        public string SKU { get; set; }
        public string ItemName { get; set; }
        public string UOM { get; set; }
        public int InQty { get; set; }
        public int OnhandNow { get; set; }
        public int RecvThru { get; set; }
        public int ShipThru { get; set; }
        public DateTime? LastShipDate { get; set; }
        public DateTime? ReceivedDate { get; set; }
        public DateTime? ArrivalDate { get; set; }
        public DateTime? PayloadCreatedOn { get; set; }
        public DateTime? LastSettledDate { get; set; }
        public int SettledDays { get; set; }
        public decimal? SettledStorageFee { get; set; }
        public decimal? Length { get; set; }
        public decimal? Width { get; set; }
        public decimal? Height { get; set; }
        public decimal? LengthCM { get; set; }
        public decimal? WidthCM { get; set; }
        public decimal? HeightCM { get; set; }
        public Guid? ContainerSize { get; set; }
        public Guid? ContainerType { get; set; }
    }
}
