using System;
using System.Collections.Generic;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// GetStorageSummary(倉儲結算 Summary，供 T2 storage settle 頁) 請求。
    /// Customer/Warehouse/Manifest 皆選填多選：Customer 空=token 群組全部客戶(有帶則越權交集)；
    /// Warehouse 空=token 群組所屬倉(異於其他列表 API 的「全部倉」語意)；Manifest 空=不過濾。
    /// </summary>
    public class TransloadStorageSummaryRequest
    {
        /// <summary>客戶(WMS PartyUID) 多選；空=群組全部客戶。</summary>
        public List<Guid> CustomerUIDs { get; set; }
        /// <summary>倉 多選；空=token 使用者群組所屬倉(WMS_Warehouse.GroupUID ∈ 使用者群組)。</summary>
        public List<Guid> WarehouseUIDs { get; set; }
        /// <summary>收貨單(inbound Manifest.UID) 多選；空=不過濾。</summary>
        public List<Guid> ManifestUIDs { get; set; }
        /// <summary>結算日(Charge Thru Date)；未帶=今天。AgingDays/結算日在庫/結算彙總皆以此為準，允許回溯。</summary>
        public DateTime? SettleDate { get; set; }
    }
}
