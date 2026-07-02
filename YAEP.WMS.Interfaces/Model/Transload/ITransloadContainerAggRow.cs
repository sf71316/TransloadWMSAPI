using System;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// 列表狀態(per package)計算用的通用聚合列，依 (倉, 料, 包裝, 櫃)。兩支查詢共用：
    /// ①TransactionLog 異動(Type/Qty 有值，PackageUID=TargetPackage)算每櫃狀態；
    /// ②PayLoad 在庫(Type=0)只用來把「櫃」對應到目前在庫的包裝(ConNo→PackageUID)。
    /// </summary>
    public interface ITransloadContainerAggRow
    {
        Guid WarehouseUID { get; set; }
        Guid ItemUID { get; set; }
        Guid PackageUID { get; set; }
        string ConNo { get; set; }
        int Type { get; set; }
        int Qty { get; set; }
    }
}
