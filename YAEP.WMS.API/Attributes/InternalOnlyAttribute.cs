using System;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web;
using System.Web.Http.Controllers;
using System.Web.Http.Filters;

namespace YAEP.WMS.Controllers.Api.Attributes
{
    /// <summary>
    /// 僅允許「本機 / 內網 / 白名單 IP」呼叫的維運端點保護(用於 CacheController：Reload/Status/Health)。
    /// 放行條件：Request.IsLocal(127.0.0.1 / ::1) 或 來源 IP 命中白名單前綴；否則回 403 Forbidden。
    /// 白名單來自 Web.config AppSettings「YAEP.WMS.API.CacheOps.AllowedIPs」(逗號分隔前綴，StartsWith 比對)；
    /// 未設定時用預設 DEFAULT_PREFIXES(本機+私網)。
    /// ⚠ 若站台前有反向代理/負載平衡，UserHostAddress 會是代理 IP → 需改讀 X-Forwarded-For 或把代理 IP 列入白名單。
    /// </summary>
    public class InternalOnlyAttribute : ActionFilterAttribute
    {
        private const string CONFIG_KEY = "YAEP.WMS.API.CacheOps.AllowedIPs";
        private const string DEFAULT_PREFIXES = "127.,::1,192.168.,10.,172.";

        public override void OnActionExecuting(HttpActionContext actionContext)
        {
            if (IsAllowed(actionContext.Request))
            {
                base.OnActionExecuting(actionContext);
                return;
            }
            actionContext.Response = actionContext.Request.CreateErrorResponse(
                HttpStatusCode.Forbidden, "This endpoint is restricted to local/internal callers.");
        }

        private static bool IsAllowed(HttpRequestMessage request)
        {
            if (IsLocal(request)) return true;

            var ip = GetClientIp(request);
            if (string.IsNullOrWhiteSpace(ip)) return false;

            var cfg = ConfigurationManager.AppSettings[CONFIG_KEY];
            var prefixes = (string.IsNullOrWhiteSpace(cfg) ? DEFAULT_PREFIXES : cfg)
                .Split(',').Select(s => s.Trim()).Where(s => s.Length > 0);
            return prefixes.Any(p => ip.StartsWith(p, StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsLocal(HttpRequestMessage request)
        {
            if (request.Properties.ContainsKey("MS_IsLocal"))
            {
                var isLocal = request.Properties["MS_IsLocal"] as Lazy<bool>;
                if (isLocal != null && isLocal.Value) return true;
            }
            if (HttpContext.Current != null) return HttpContext.Current.Request.IsLocal;
            return false;
        }

        private static string GetClientIp(HttpRequestMessage request)
        {
            try
            {
                if (HttpContext.Current != null && HttpContext.Current.Request != null)
                    return HttpContext.Current.Request.UserHostAddress;
                if (request.Properties.ContainsKey("MS_HttpContext"))
                {
                    dynamic ctx = request.Properties["MS_HttpContext"];
                    return ctx?.Request?.UserHostAddress;
                }
            }
            catch { /* 取不到 IP 視為不放行 */ }
            return null;
        }
    }
}
