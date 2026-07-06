using System;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// GetManifestList 每張 manifest 的聚合列：櫃數/總量(Type=1 PayLoad)/到倉日/櫃號清單/倉名/異動者。
    /// </summary>
    public interface ITransloadManifestAggRow
    {
        Guid UID { get; set; }
        string ManifestNo { get; set; }
        string ManifestName { get; set; }
        Guid PartyUID { get; set; }
        Guid WarehouseUID { get; set; }
        string RefNo { get; set; }
        int Status { get; set; }
        string WarehouseName { get; set; }
        int Cnt { get; set; }
        int Qty { get; set; }
        string UOM { get; set; }
        DateTime? Arr { get; set; }
        string ConNos { get; set; }
        string CreatedBy { get; set; }
        DateTime? CreatedOn { get; set; }
        string ModifiedBy { get; set; }
        DateTime? ModifiedOn { get; set; }
    }
}
