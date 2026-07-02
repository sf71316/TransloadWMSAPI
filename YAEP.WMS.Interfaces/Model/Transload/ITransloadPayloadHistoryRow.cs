using System;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// 庫存異動歷程列（WMS_Payload_TransactionLog）：某料在各櫃的收貨/上架/出貨等異動。
    /// Type：1102100=收貨、1102200=上架/移動、1102400=出貨（Controller 轉成動作名）。
    /// ConNo 取自 PayLoad→Vessel.RefNo；Qty=QtyAfterTX(帶正負，出貨為負)。
    /// </summary>
    public interface ITransloadPayloadHistoryRow
    {
        DateTime? CreatedOn { get; set; }
        int Type { get; set; }
        string ConNo { get; set; }
        string FromPackage { get; set; }
        string ToPackage { get; set; }
        Guid ToPackageUID { get; set; }
        string FromSlot { get; set; }
        string ToSlot { get; set; }
        int Qty { get; set; }
        string Description { get; set; }
    }
}
