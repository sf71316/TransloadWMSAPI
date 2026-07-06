using System;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// Inbound Detail「Inventory」Tab 的每列（grain = 每 VesselManifest = 每收貨行/計費 key）。
    /// Onhand=現況在庫(by vm)；AgingDays 由 BLL 算(未結算)；已結算天數/金額/最晚結算日來自結算歷程；
    /// Pallet 層尺寸供前端呼叫 T2 GetWarehouseStoreagePrice 算「預估 StorageFee」。
    /// </summary>
    public interface ITransloadManifestInventoryRow
    {
        Guid VesselManifestUID { get; set; }
        Guid ItemUID { get; set; }
        string SKU { get; set; }
        string ItemName { get; set; }
        string UOM { get; set; }
        /// <summary>現況在庫量(by vm；Type=1/Status=500 SUM Quantity，包裝單位數)。</summary>
        int Onhand { get; set; }
        /// <summary>該 vm 在庫 payload 最早 ReceivedDate(無結算時 aging 起算/T2 startDate)。</summary>
        DateTime? ReceivedDate { get; set; }
        /// <summary>最晚結算日(有則 aging 從此起算/T2 startDate)。</summary>
        DateTime? LastSettledDate { get; set; }
        /// <summary>該 vm 所屬 Vessel 的到倉日(aging 起算 fallback：ReceivedDate null 時用)。</summary>
        DateTime? ArrivalDate { get; set; }
        /// <summary>該 vm 在庫 payload 最早建立時間(aging 起算最終 fallback：ReceivedDate/ArrivalDate 皆 null 時用)。</summary>
        DateTime? PayloadCreatedOn { get; set; }
        /// <summary>已結算天數累計(SUM SettledDays)。</summary>
        int SettledDays { get; set; }
        /// <summary>已結算金額(SUM SettledAmount；T2 回寫，已結算 StorageFee 顯示來源)。</summary>
        decimal? SettledStorageFee { get; set; }
        // --- Pallet(root)層尺寸；英吋與公分兩套(T2 單位待 Phase 0 確認) ---
        decimal? Length { get; set; }
        decimal? Width { get; set; }
        decimal? Height { get; set; }
        decimal? LengthCM { get; set; }
        decimal? WidthCM { get; set; }
        decimal? HeightCM { get; set; }
        // --- 櫃屬性(該 vm 所屬 Vessel；供 Inventory tab 抓 T2 費用，先不顯示) ---
        /// <summary>櫃尺寸 = Vessel.ContainerSize(T2 ContainerSizes.UID)。</summary>
        Guid? ContainerSize { get; set; }
        /// <summary>櫃型號 = Vessel.ContainerType(T2 ContainerTypes.UID)。</summary>
        Guid? ContainerType { get; set; }
        // --- 表頭(同 manifest 重複) ---
        string ManifestName { get; set; }
        Guid PartyUID { get; set; }
        Guid WarehouseUID { get; set; }
    }
}
