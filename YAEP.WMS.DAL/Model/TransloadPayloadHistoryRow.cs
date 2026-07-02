using System;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Model
{
    /// <summary>庫存異動歷程（WMS_Payload_TransactionLog）的 Dapper 投影列。</summary>
    internal class TransloadPayloadHistoryRow : ITransloadPayloadHistoryRow
    {
        public DateTime? CreatedOn { get; set; }
        public int Type { get; set; }
        public string ConNo { get; set; }
        public string FromPackage { get; set; }
        public string ToPackage { get; set; }
        public Guid ToPackageUID { get; set; }
        public string FromSlot { get; set; }
        public string ToSlot { get; set; }
        public int Qty { get; set; }
        public string Description { get; set; }
    }
}
