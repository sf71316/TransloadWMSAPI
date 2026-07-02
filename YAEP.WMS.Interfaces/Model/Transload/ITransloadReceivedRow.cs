using System;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// GetInventory 狀態計算用：原收量(received)，依 (WarehouseUID, ItemUID, PackageUID) 聚合。
    /// ReceivedQty = SUM(WMS_WorkOrder_Payload.Qty, 收貨工單 WorkOrder.Type=1, wo/wpl.Status&gt;0)；原生包裝單位數。
    /// 與在庫(ITransloadPayloadOnhandRow) 分開算，BLL 各自換算件數後再合併狀態。
    /// </summary>
    public interface ITransloadReceivedRow
    {
        Guid WarehouseUID { get; set; }
        Guid ItemUID { get; set; }
        Guid PackageUID { get; set; }
        int ReceivedQty { get; set; }
    }
}
