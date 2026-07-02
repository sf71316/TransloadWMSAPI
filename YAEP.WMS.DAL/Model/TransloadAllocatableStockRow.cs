using System;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Model
{
    /// <summary>TransloadAllocatePlanner 可配 onhand Stock payload 的 Dapper 投影列。</summary>
    internal class TransloadAllocatableStockRow : ITransloadAllocatableStockRow
    {
        public Guid PayloadUID { get; set; }
        public Guid ItemUID { get; set; }
        public int Quantity { get; set; }
        public Guid OriginalPackageUID { get; set; }
        public Guid SlotUID { get; set; }
        public Guid? VesselUID { get; set; }
        public DateTime? ArrivalDate { get; set; }
    }
}
