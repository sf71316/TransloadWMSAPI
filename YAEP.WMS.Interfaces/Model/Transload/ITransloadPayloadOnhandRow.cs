using System;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// GetInventory(以 PayLoad 為準) 用：依 (WarehouseUID, ItemUID, PackageUID) 聚合的在庫列。
    /// OnHandQty = SUM(WMS_PayLoad.Quantity, Type=1 Stock, Status=500 Active)；原生包裝單位數。
    /// AllocatedQty = SUM(WMS_PayLoad.Quantity, Type=2 Allocated, Status=500)；原生包裝單位數。
    /// </summary>
    public interface ITransloadPayloadOnhandRow
    {
        Guid WarehouseUID { get; set; }
        Guid ItemUID { get; set; }
        Guid PackageUID { get; set; }
        int OnHandQty { get; set; }
        int AllocatedQty { get; set; }
    }
}
