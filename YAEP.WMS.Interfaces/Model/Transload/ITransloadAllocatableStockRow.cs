using System;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// TransloadAllocatePlanner 用：某料可配的 onhand Stock payload 候選列。
    /// 依 ArrivalDate FIFO 排序(舊先)；指定來源時只回該 PayloadUID。
    /// </summary>
    public interface ITransloadAllocatableStockRow
    {
        Guid PayloadUID { get; set; }
        Guid ItemUID { get; set; }
        int Quantity { get; set; }
        /// <summary>該 Stock payload 的包裝層 UID(pl.PackageUID)。</summary>
        Guid OriginalPackageUID { get; set; }
        Guid SlotUID { get; set; }
        Guid? VesselUID { get; set; }
        /// <summary>來源櫃到倉日(WMS_Vessel.ArrivalDate)；FIFO 排序鍵。</summary>
        DateTime? ArrivalDate { get; set; }
    }
}
