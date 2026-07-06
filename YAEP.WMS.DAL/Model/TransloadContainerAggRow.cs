using System;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Model
{
    /// <summary>列表狀態(per package)用的 Dapper 投影列：依 (倉, 料, 包裝, 櫃) 聚合。</summary>
    internal class TransloadContainerAggRow : ITransloadContainerAggRow
    {
        public Guid WarehouseUID { get; set; }
        public Guid ItemUID { get; set; }
        public Guid PackageUID { get; set; }
        public string ConNo { get; set; }
        public int Type { get; set; }
        public int Qty { get; set; }
    }
}
