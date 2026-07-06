using System;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Model
{
    /// <summary>GetInventory(以 PayLoad 為準) 的 Dapper 投影列：依 (倉, 料, 包裝) 聚合 OnHand/Allocated。</summary>
    internal class TransloadPayloadOnhandRow : ITransloadPayloadOnhandRow
    {
        public Guid WarehouseUID { get; set; }
        public Guid ItemUID { get; set; }
        public Guid PackageUID { get; set; }
        public int OnHandQty { get; set; }
        public int AllocatedQty { get; set; }
    }
}
