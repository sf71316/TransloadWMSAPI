using System;
using System.Globalization;
using System.Linq;
using System.Web.Hosting;
using System.Web.Http;
using System.Web.Mvc;
using System.Web.Routing;
using YAEP.WMS.API;
using YAEP.WMS.Language.Resources;
using YAEP.WMS.Cache;
using YAEP.WMS.Cache.Redis;
using YAEP.WMS.Cache.Redis.Controllers;
using OpenTelemetry.Trace;
using OpenTelemetry;
using OpenTelemetry.Resources;
using YAEP.WMS.API.Code;
using YAEP.WMS.API.Models;
using YAEP.WMS.Tracing.Jaeger;
using YAEP.WMS.Cache.CacheManager;

namespace YAEP.WMS.Api
{
    public class WebApiApplication : System.Web.HttpApplication
    {
        private TracerProvider tracerProvider;
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            GlobalConfiguration.Configure(WebApiConfig.Register);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            GlobalConfiguration.Configuration.Formatters.XmlFormatter.SupportedMediaTypes.Clear();

            if (!DrKnowAll.IsInitialized)
            {
                this.loadCache();
            }
            CacheManager.CreateInstance().LoadCache();

            DefaultAppSettings defaultAppSettings = new DefaultAppSettings();
            DefaultAppConfigure Config = new DefaultAppConfigure(defaultAppSettings);
            JaegerHelper.CreateInstance(Config);

        }
        protected void Application_BeginRequest(object sender, EventArgs e)
        {
            SetLanguage();
            //if (HttpContext.Current.Request.HttpMethod == "OPTIONS")
            //{
            //    //These headers are handling the "pre-flight" OPTIONS call sent by the browser
            //    HttpContext.Current.Response.AddHeader("Access-Control-Allow-Origin", "*");
            //    HttpContext.Current.Response.AddHeader("Access-Control-Allow-Methods", "GET, POST, PUT, DELETE");
            //    HttpContext.Current.Response.AddHeader("Access-Control-Allow-Headers", "Content-Type, Accept, Authorization");
            //    HttpContext.Current.Response.AddHeader("Access-Control-Allow‌​-Credentials", "true");
            //    HttpContext.Current.Response.AddHeader("Access-Control-Max-Age", "9999999");
            //    HttpContext.Current.Response.End();
            //}

        }
        protected void Application_EndRequest(object sender, EventArgs e)
        {
            // CORS 兜底：EnableCors 只在 Web API 管線正常走完時加標頭；冷啟動(DrKnowAll 初始化中 401 -100)、
            // 未處理例外(500)、App Pool 回收窗口等錯誤回應會漏掉 ACAO，瀏覽器一律誤報成 CORS blocked，
            // 掩蓋真正錯誤。凡帶 Origin 的請求，回應缺 ACAO 就補 *（Transload CORS 為 SupportsCredentials=false，
            // 回 * 安全；已有標頭(EnableCors 加過)則不動，避免重複標頭同樣觸發 CORS 錯誤）。
            try
            {
                var ctx = System.Web.HttpContext.Current;
                if (ctx == null || string.IsNullOrEmpty(ctx.Request.Headers["Origin"])) return;
                if (ctx.Response.Headers["Access-Control-Allow-Origin"] == null)
                {
                    ctx.Response.AddHeader("Access-Control-Allow-Origin", "*");
                    if (string.Equals(ctx.Request.HttpMethod, "OPTIONS", StringComparison.OrdinalIgnoreCase))
                    {
                        ctx.Response.AddHeader("Access-Control-Allow-Methods", "GET, POST, PUT, DELETE, OPTIONS");
                        ctx.Response.AddHeader("Access-Control-Allow-Headers", "Content-Type, Accept, Authorization");
                    }
                }
            }
            catch { /* 兜底邏輯不得影響正常回應（classic pipeline 等環境 Response.Headers 不可用時略過） */ }
        }
        private void SetLanguage()
        {
            // 強迫.net framework 回傳英文訊息
            System.Threading.Thread.CurrentThread.CurrentCulture =
                new System.Globalization.CultureInfo("en-US");
            System.Threading.Thread.CurrentThread.CurrentUICulture =
                new System.Globalization.CultureInfo("en-US");
            CultureInfo culture;
            try
            {
                var language = Request.Headers.GetValues("Accept-Language");
                if (language != null && language.Count() > 0)
                {
                    culture = new System.Globalization.CultureInfo(language.First().Split(',')[0]);
                }
                else
                {
                    culture = new System.Globalization.CultureInfo("en-us");
                }

            }
            catch
            {
                culture = new System.Globalization.CultureInfo("en-us");
            }
            Language.Resources.Resource.Culture = culture;
        }

        private void loadCache()
        {
            HostingEnvironment.QueueBackgroundWorkItem(ctor =>
            {
                DrKnowAll.Reload(DrKnowAllKeys.ALL);

                DrKnowAll.IsInitialized = true;
            });
        }

    }
}
