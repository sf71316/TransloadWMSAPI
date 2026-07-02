using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using System.Web.Http.Cors;
using YAEP.WMS.Api.Code;
using YAEP.WMS.Cache;          // DrKnowAllKeys
using YAEP.WMS.Cache.Redis;    // DrKnowAll
using YAEP.WMS.Controllers.Api.Attributes;  // Authentication / SkipAuthentication

namespace YAEP.WMS.API.Controllers
{
    /// <summary>
    /// 快取維運 API（route：/api/Cache/{Action}）。健康檢查(Redis vs DB 筆數)、重載進度監看、強制重載。
    /// 安全：類別掛 [InternalOnly] → 僅本機/內網/白名單 IP 可呼叫（Web.config YAEP.WMS.API.CacheOps.AllowedIPs），公網一律 403。
    /// 注意：本專案的 AuthenticationAttribute **不理會 SkipAuthentication**、且會先以 IsInitialized 擋 -100。
    /// 故設計：Status/Reload 不掛 [Authentication] → 系統準備中/免 token 也能監看診斷（已有 InternalOnly 把關來源）；
    /// Health 仍掛 [Authentication]（要 token 才有 auth context 算 DB 筆數，屬功能需求）。
    /// </summary>
    [EnableCors(origins: "*", headers: "Content-Type, Accept, Authorization", methods: "GET, POST, PUT, DELETE", SupportsCredentials = true)]
    [InternalOnly]
    public class CacheController : AbstractApiController
    {
        /// <summary>
        /// 快取健康檢查：各主檔「Redis 筆數 vs DB 筆數」對照 + IsInitialized。
        /// Redis 筆數直接 RetrieveAll(不觸發 reload，不會自己引發卡住)；DB 筆數對齊各快取載入來源。
        /// Status：EMPTY!=快取空但DB有(必有問題)、DIFF=不一致、OK=相同、n/a=DB取不到。
        /// GET /api/Cache/Health (需帶 token；系統準備中會被擋，那時改看 Status)
        /// </summary>
        [HttpGet]
        [ActionName("Health")]
        public IHttpActionResult Health()
        {
            var redis = DrKnowAll.GetCacheCounts() ?? new Dictionary<string, int>();

            // DB 筆數全部走 DAL 純 SQL，不經 PartyManager/SSO(無 auth 時可能卡住)。
            var db = new Dictionary<string, int>();
            try
            {
                InitDIRoot();
                var orderMgr = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
                var dbRs = orderMgr.GetMasterDataDbCounts();
                if (dbRs != null && dbRs.Success && dbRs.Content != null) db = dbRs.Content;
            }
            catch { /* DB 取不到不致命，該列顯示 n/a */ }

            var types = new[] { "Customer", "Product", "Package", "PackageUom", "PackageVersion", "ProductCategory", "Warehouse", "Group" };
            var rows = types.Select(t =>
            {
                int r = redis.ContainsKey(t) ? redis[t] : -1;
                int d = db.ContainsKey(t) ? db[t] : -1;
                string status = (d < 0) ? "n/a"
                    : (r < 0) ? "redis-err"
                    : (r == 0 && d > 0) ? "EMPTY!"
                    : (r == d) ? "OK"
                    : "DIFF";
                return new { Type = t, RedisCount = r, DbCount = d, Status = status };
            }).ToList();

            return this.Json(this.GetSuccessResult(new
            {
                IsInitialized = DrKnowAll.IsInitialized,
                Caches = rows,
            }));
        }

        /// <summary>
        /// 快取重載進度：正在載哪一類、已完成幾類(各類耗時)、總耗時、IsReloading/IsInitialized。
        /// 用於監看大快取重整，不用盲等。GET /api/Cache/Status
        /// </summary>
        [HttpGet]
        [ActionName("Status")]
        public IHttpActionResult Status()
        {
            return this.Json(this.GetSuccessResult(DrKnowAll.GetReloadStatus()));
        }

        // 分組(scope) → keys。scope 互斥、聯集即全部 14 類。各組內 keys 順序＝ALL 標準順序(含依賴)。
        private static readonly Dictionary<string, DrKnowAllKeys[]> SCOPE_KEYS =
            new Dictionary<string, DrKnowAllKeys[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "geo",       new[]{ DrKnowAllKeys.Country, DrKnowAllKeys.State, DrKnowAllKeys.City, DrKnowAllKeys.Zip } },
            { "party",     new[]{ DrKnowAllKeys.Group, DrKnowAllKeys.User, DrKnowAllKeys.Customer } },
            { "warehouse", new[]{ DrKnowAllKeys.Warehouse } },
            { "product",   new[]{ DrKnowAllKeys.ProductCategory, DrKnowAllKeys.ProductCategoryRelation, DrKnowAllKeys.Product, DrKnowAllKeys.PackageUom, DrKnowAllKeys.PackageVersion, DrKnowAllKeys.Package } },
        };
        // 輸出時依此順序串接所選分組 → keys 一律為 ALL 標準順序。
        private static readonly string[] SCOPE_ORDER = { "geo", "party", "warehouse", "product" };

        /// <summary>解析 scope(逗號分隔、可多選；空/all=全部)。成功回 true 並輸出 keys(標準順序)與選到的分組名。無效分組回 false。</summary>
        private static bool TryResolveScope(string scope, out List<DrKnowAllKeys> keys, out List<string> scopeNames)
        {
            keys = new List<DrKnowAllKeys>();
            scopeNames = new List<string>();
            var selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(scope) || scope.Trim().Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var s in SCOPE_ORDER) selected.Add(s);
            }
            else
            {
                foreach (var tok in scope.Split(',').Select(t => t.Trim()).Where(t => t.Length > 0))
                {
                    if (!SCOPE_KEYS.ContainsKey(tok)) return false; // 無效分組
                    selected.Add(tok);
                }
                if (selected.Count == 0) return false;
            }
            foreach (var s in SCOPE_ORDER)
            {
                if (!selected.Contains(s)) continue;
                scopeNames.Add(s);
                keys.AddRange(SCOPE_KEYS[s]);
            }
            return true;
        }

        /// <summary>
        /// 強制重載主檔快取(背景執行)，搭配 Status 監看進度。可用 scope 只重整部分分組以縮短維護窗。
        /// scope(逗號分隔、可多選)：all(預設) / geo / party / warehouse / product；空白=all(向後相容)。
        /// 範例：/api/Cache/Reload?scope=product,party
        /// ⚠ 為何需要：IsInitialized 存 Redis，重啟 app 的 loadCache 會因 IsInitialized 已 true 而跳過 → 重啟不會重載。
        /// 重載期間設 IsInitialized=false → 一般 [Authentication] 端點收 -100「準備中」(不讀半載快取/不觸發 lazy reload 風暴)；
        /// 本 controller 無 [Authentication] → Status/Reload 仍可監看；finally 確保異常也恢復。已在重載中則不重複觸發。
        /// GET/POST /api/Cache/Reload
        /// </summary>
        [HttpGet]
        [HttpPost]
        [ActionName("Reload")]
        public IHttpActionResult Reload(string scope = null)
        {
            List<DrKnowAllKeys> keys;
            List<string> scopeNames;
            if (!TryResolveScope(scope, out keys, out scopeNames) || keys.Count == 0)
            {
                return this.Json(this.GetSuccessResult(new { Queued = false, Message = "Invalid scope. 可用值(逗號分隔、可多選)：all, geo, party, warehouse, product。" }));
            }

            // 同步原子卡關：避免「Queued 後、背景 BeginAll 前」空窗造成並行重整(會卡 IsInitialized=false)。
            if (!DrKnowAll.TryBeginReload())
            {
                return this.Json(this.GetSuccessResult(new { Queued = false, Message = "Already reloading. Poll /api/Cache/Status for progress." }));
            }

            var targetKeys = keys; // 傳入背景閉包
            System.Web.Hosting.HostingEnvironment.QueueBackgroundWorkItem(ct =>
            {
                // 重載期間設 IsInitialized=false → 一般請求收 -100「準備中」(避免讀半載快取→T2-NA/收貨失敗、或 lazy reload 風暴)。
                // ReloadKeys 逐類失敗 try/catch 後仍走完；finally 確保即使整批異常也恢復 true、不卡「準備中」。
                try
                {
                    DrKnowAll.IsInitialized = false;
                    DrKnowAll.ReloadKeys(targetKeys);
                }
                finally
                {
                    DrKnowAll.IsInitialized = true;
                }
            });
            return this.Json(this.GetSuccessResult(new
            {
                Queued = true,
                Scope = scopeNames,
                Keys = keys.Select(k => k.ToString()).ToList(),
                Message = "Reload queued. 重載期間系統會顯示『準備中』(一般請求 -100)，完成後恢復。Poll /api/Cache/Status for progress."
            }));
        }
    }
}
