using System;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Model
{
    /// <summary>
    /// GetManifestDetail 的 Dapper 投影列（對映 SELECT 結果，非實體資料表）。
    /// </summary>
    internal class TransloadManifestDetailRowModel : ITransloadManifestDetailRowModel
    {
        public string ConNo { get; set; }
        public string SealNo { get; set; }
        public DateTime? ArrivalDate { get; set; }
        public Guid? ContainerSize { get; set; }
        public int? LoadingType { get; set; }
        public int? StackableType { get; set; }
        public decimal? Weight { get; set; }
        public decimal? Volume { get; set; }
        public decimal? StorageQty { get; set; }
        public Guid? StorageUOM { get; set; }
        public string SKU { get; set; }
        public string ItemName { get; set; }
        public int Qty { get; set; }
        public string UOM { get; set; }
        public Guid PayloadUID { get; set; }
        public Guid ItemUID { get; set; }
        public Guid? PackageUID { get; set; }
        public string ManifestName { get; set; }
        public Guid PartyUID { get; set; }
        public Guid WarehouseUID { get; set; }
        public string Description { get; set; }
        public int? OnhandQty { get; set; }
        public DateTime? ReceivedDate { get; set; }
        public DateTime? SettledDate { get; set; }
        public DateTime? PayloadCreatedOn { get; set; }
    }
}
