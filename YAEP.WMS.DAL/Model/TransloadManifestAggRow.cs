using System;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Model
{
    /// <summary>GetManifestList 聚合查詢的 Dapper 投影列。</summary>
    internal class TransloadManifestAggRow : ITransloadManifestAggRow
    {
        public Guid UID { get; set; }
        public string ManifestNo { get; set; }
        public string ManifestName { get; set; }
        public Guid PartyUID { get; set; }
        public Guid WarehouseUID { get; set; }
        public string RefNo { get; set; }
        public int Status { get; set; }
        public string WarehouseName { get; set; }
        public int Cnt { get; set; }
        public int Qty { get; set; }
        public string UOM { get; set; }
        public DateTime? Arr { get; set; }
        public string ConNos { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? CreatedOn { get; set; }
        public string ModifiedBy { get; set; }
        public DateTime? ModifiedOn { get; set; }
    }
}
