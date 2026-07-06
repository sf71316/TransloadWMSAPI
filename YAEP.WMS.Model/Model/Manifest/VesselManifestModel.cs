using Dapper.Contrib.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YAEP.Data.ORM.Attributes;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.Model
{
    [Serializable()]
    [Table("WMS_Vessel_Manifest")]
    [DbTable("WMS_Vessel_Manifest")]
    public class VesselManifestModel : IVesselManifestModel
    {
        [ExplicitKey]
        [DbColumn("UID", IsPrimaryKey = true)]
        public Guid UID { get; set; }
        [ExplicitKey]
        public string ID { get; set; }
        public string Name { get; set; }
        public int? Type { get; set; }
        public Guid PartyUID { get; set; }
        public Guid BolUID { get; set; }
        public Guid VesselUID { get; set; }
        public Guid ItemUID { get; set; }
        public Guid PackageUID { get; set; }
        public string RefNo { get; set; }
        public decimal Volume { get; set; }
        public decimal Weight { get; set; }
        public int Qty { get; set; }
        public int? Status { get; set; }
        public string Description { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? CreatedOn { get; set; }
        public string ModifiedBy { get; set; }
        public DateTime? ModifiedOn { get; set; }
        public Guid ManifestItemUID { get; set; }
        [Dapper.Contrib.Extensions.Write(false)]
        public int OnhandType { get; set; }
        [Dapper.Contrib.Extensions.Write(false)]
        public Guid? SourcePayloadUID { get; set; }
        public decimal? StorageQty { get; set; }
        public Guid? StorageUOM { get; set; }
    }
}
