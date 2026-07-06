using System;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Model
{
    /// <summary>GetManifestInventory 的 Dapper 投影列（per VesselManifest）。</summary>
    internal class TransloadManifestInventoryRow : ITransloadManifestInventoryRow
    {
        public Guid VesselManifestUID { get; set; }
        public Guid ItemUID { get; set; }
        public string SKU { get; set; }
        public string ItemName { get; set; }
        public string UOM { get; set; }
        public int Onhand { get; set; }
        public DateTime? ReceivedDate { get; set; }
        public DateTime? LastSettledDate { get; set; }
        public DateTime? ArrivalDate { get; set; }
        public DateTime? PayloadCreatedOn { get; set; }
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
        public string ManifestName { get; set; }
        public Guid PartyUID { get; set; }
        public Guid WarehouseUID { get; set; }
    }
}
