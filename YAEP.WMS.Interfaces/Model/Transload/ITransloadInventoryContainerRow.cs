using System;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// GetInventoryContainers 的投影列：某料在各櫃(Vessel)/儲位(Slot) 的在庫量 + 收貨日。
    /// </summary>
    public interface ITransloadInventoryContainerRow
    {
        string Vessel { get; set; }
        string Slot { get; set; }
        int Qty { get; set; }
        DateTime? Received { get; set; }
    }
}
