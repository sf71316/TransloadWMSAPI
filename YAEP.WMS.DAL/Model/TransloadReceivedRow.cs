using System;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Model
{
    /// <summary>GetInventory 狀態計算用：原收量(WorkOrder_Payload) 依 (倉, 料, 包裝) 聚合的 Dapper 投影列。</summary>
    internal class TransloadReceivedRow : ITransloadReceivedRow
    {
        public Guid WarehouseUID { get; set; }
        public Guid ItemUID { get; set; }
        public Guid PackageUID { get; set; }
        public int ReceivedQty { get; set; }
    }
}
