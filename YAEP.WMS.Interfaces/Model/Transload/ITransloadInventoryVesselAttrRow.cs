using System;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// GetInventory 用：在庫 PayLoad(Type=1、Status=500) 的櫃(Vessel)屬性投影列，供 controller 依 item+倉
    /// 聚合「最早到倉的代表櫃」的 Stackable/Weight/Volume + 到倉日 + 櫃號清單。
    /// </summary>
    public interface ITransloadInventoryVesselAttrRow
    {
        Guid ItemUID { get; set; }
        Guid? WarehouseUID { get; set; }
        Guid PackageUID { get; set; }
        string RefNo { get; set; }
        DateTime? Arr { get; set; }
        int? StackableType { get; set; }
        decimal? Weight { get; set; }
        decimal? Volume { get; set; }
    }
}
