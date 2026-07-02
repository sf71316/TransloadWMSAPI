using System;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Model
{
    /// <summary>GetInventoryContainers 的 Dapper 投影列。</summary>
    internal class TransloadInventoryContainerRow : ITransloadInventoryContainerRow
    {
        public string Vessel { get; set; }
        public string Slot { get; set; }
        public int Qty { get; set; }
        public DateTime? Received { get; set; }
    }
}
