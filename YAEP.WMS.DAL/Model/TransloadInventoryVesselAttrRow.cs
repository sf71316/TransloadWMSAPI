using System;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Model
{
    /// <summary>GetInventory #4 區塊（櫃屬性）的 Dapper 投影列。</summary>
    internal class TransloadInventoryVesselAttrRow : ITransloadInventoryVesselAttrRow
    {
        public Guid ItemUID { get; set; }
        public Guid? WarehouseUID { get; set; }
        public Guid PackageUID { get; set; }
        public string RefNo { get; set; }
        public DateTime? Arr { get; set; }
        public DateTime? AgingStart { get; set; }
        public int? LoadingType { get; set; }
        public int? StackableType { get; set; }
        public decimal? Weight { get; set; }
        public decimal? Volume { get; set; }
    }
}
