using System;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.DAL.Model
{
    /// <summary>GetShipmentList 的 Dapper 投影列。</summary>
    internal class TransloadShipmentListRow : ITransloadShipmentListRow
    {
        public Guid UID { get; set; }
        public string ID { get; set; }
        public string RefNo { get; set; }
        public Guid ManifestUID { get; set; }
        public string Contact { get; set; }
        public string ShipToCity { get; set; }
        public string ShipToState { get; set; }
        public string TrackingNumber { get; set; }
        public string Carrier { get; set; }
        public DateTime? DeliveryDate { get; set; }
        public int? Status { get; set; }
        public DateTime? CreatedOn { get; set; }
        public Guid? PartyUID { get; set; }
        public Guid? WarehouseUID { get; set; }
        public string ManifestRefNo { get; set; }
        public string ManifestName { get; set; }
        public string ManifestNo { get; set; }
        public string CreatedBy { get; set; }
        public string ModifiedBy { get; set; }
        public DateTime? ModifiedOn { get; set; }
        public int? ShippedQty { get; set; }
        public string UOM { get; set; }
        public DateTime? ShippedDate { get; set; }
    }
}
