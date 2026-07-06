using System;
using System.Collections.Generic;
using System.Linq;

namespace YAEP.WMS.Cache.Redis
{
    public static partial class DrKnowAll
    {
        /// <summary>
        /// 各主檔快取在 Redis 的「實際筆數」。直接對共用 controller RetrieveAll，
        /// **不觸發 reload-if-empty**（避免健康檢查自身引發全量重載/卡住）。取不到回 -1。
        /// 供 TransloadController.CacheHealth 與 DB 筆數對照，快取一缺即可一眼看出。
        /// </summary>
        public static Dictionary<string, int> GetCacheCounts()
        {
            int Safe(Func<int> f) { try { return f(); } catch { return -1; } }
            return new Dictionary<string, int>
            {
                ["Customer"] = Safe(() => Rc.Customer.RetrieveAll().Count()),
                ["Product"] = Safe(() => Rc.Product.RetrieveAll().Count()),
                ["Package"] = Safe(() => Rc.Package.RetrieveAll().Count()),
                ["PackageUom"] = Safe(() => Rc.PackageUom.RetrieveAll().Count()),
                ["PackageVersion"] = Safe(() => Rc.PackageVersion.RetrieveAll().Count()),
                ["ProductCategory"] = Safe(() => Rc.ProductCategory.RetrieveAll().Count()),
                ["Warehouse"] = Safe(() => Rc.Warehouse.RetrieveAll().Count()),
                ["Group"] = Safe(() => Rc.Group.RetrieveAll().Count()),
            };
        }
    }
}
