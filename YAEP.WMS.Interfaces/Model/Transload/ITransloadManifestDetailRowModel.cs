using System;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// Transload 收貨明細的「平面查詢列」契約（GetManifestDetail 用）。
    /// 每列 = 某櫃(Vessel)下的一筆 SKU；櫃屬性(Seal/尺寸/Loading/Stackable/Weight/Volume) 為該櫃共用值。
    /// </summary>
    public interface ITransloadManifestDetailRowModel
    {
        string ConNo { get; set; }
        string SealNo { get; set; }
        DateTime? ArrivalDate { get; set; }
        Guid? ContainerSize { get; set; }
        int? LoadingType { get; set; }
        int? StackableType { get; set; }
        decimal? Weight { get; set; }
        decimal? Volume { get; set; }
        decimal? StorageQty { get; set; }
        Guid? StorageUOM { get; set; }
        string SKU { get; set; }
        string ItemName { get; set; }
        int Qty { get; set; }
        string UOM { get; set; }
        /// <summary>該列對應的 onhand Stock PayloadUID(供出貨指定來源)。</summary>
        Guid PayloadUID { get; set; }
        /// <summary>該 payload 的品項 UID(換算件數用)。</summary>
        Guid ItemUID { get; set; }
        /// <summary>該 payload 的包裝層 UID(換算件數用，配合包裝樹算 QtyPerPackage)。</summary>
        Guid? PackageUID { get; set; }
        // --- 表頭欄位(同張 manifest 各列重複；BLL 取第一筆組表頭) ---
        /// <summary>收貨單名稱(WMS_Manifest.Name)。</summary>
        string ManifestName { get; set; }
        /// <summary>客戶 PartyUID(WMS_Manifest.PartyUID)。</summary>
        Guid PartyUID { get; set; }
        /// <summary>倉庫 UID(WMS_Manifest.WarehouseUID)。</summary>
        Guid WarehouseUID { get; set; }
        /// <summary>備註(WMS_Manifest.Description)。</summary>
        string Description { get; set; }
        // --- Tab1 aging 用(GetManifestReceivedRows 才填) ---
        /// <summary>該收貨 payload 目前在庫量(WMS_PayLoad.Quantity；出清後為 0)。</summary>
        int? OnhandQty { get; set; }
        /// <summary>該收貨 payload 的 ReceivedDate(aging 基準；收貨完成寫入)。</summary>
        DateTime? ReceivedDate { get; set; }
        /// <summary>該 payload 對應 VesselManifest 的最晚結算日(WMS_Vessel_Manifest_Settlement)；有值時 aging 從此起算。</summary>
        DateTime? SettledDate { get; set; }
        /// <summary>該 payload 建立時間(aging 起算最終 fallback：ReceivedDate/ArrivalDate 皆 null 的舊資料用)。</summary>
        DateTime? PayloadCreatedOn { get; set; }
    }
}
