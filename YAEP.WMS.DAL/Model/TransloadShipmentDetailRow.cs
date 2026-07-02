using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Model
{
    /// <summary>GetShipmentDetail 的 Dapper 投影列。</summary>
    internal class TransloadShipmentDetailRow : ITransloadShipmentDetailRow
    {
        public string SKU { get; set; }
        public string ItemName { get; set; }
        public int Qty { get; set; }
        public int? AgingDays { get; set; }
    }
}
