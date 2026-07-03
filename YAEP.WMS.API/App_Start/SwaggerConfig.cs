using System;
using System.IO;
using System.Linq;
using System.Web.Hosting;
using System.Web.Http;
using Swashbuckle.Application;
using WebActivatorEx;

[assembly: PreApplicationStartMethod(typeof(YAEP.WMS.API.SwaggerConfig), "Register")]

namespace YAEP.WMS.API
{
    /// <summary>
    /// Swagger(Swashbuckle 5.6) 設定：API 說明文件，取代原 /Help(HelpPage 已移除，根路徑 302 導到 /swagger)。
    /// UI：/swagger；文件 JSON：/swagger/docs/v1。
    /// - XML 註解：吃建置產出的 bin\YAEP.WMS.API.xml(csproj DocumentationFile)，controller/// 註解直接變說明。
    /// - 認證：右上 apiKey 欄輸入「Bearer {token}」(帶入 Authorization header)；token 用 /api/auth/applogin 取得。
    /// - 路由為 api/{controller}/{action}/{id} 動作式：同名 action 多載以 First() 消歧。
    /// </summary>
    public class SwaggerConfig
    {
        public static void Register()
        {
            GlobalConfiguration.Configuration
                .EnableSwagger(c =>
                {
                    c.SingleApiVersion("v1", "YAEP WMS API")
                        .Description("YAEP WMS(倉儲管理系統) Web API。認證：先呼叫 POST /api/auth/applogin 取得 JWT，" +
                                     "再於右上 api_key 欄填「Bearer {token}」。回應一律為 APIResult 信封 { IsComplete, Code, Message, Data }。");
                    // Authorization header(JWT)：UI 端由下方 EnableApiKeySupport 帶入。
                    c.ApiKey("apiKey")
                        .Description("JWT 授權：填「Bearer {token}」(含 Bearer 前綴)")
                        .Name("Authorization")
                        .In("header");
                    // XML 註解(controller/action/// 說明)。IIS 下用 HostingEnvironment 解實體路徑。
                    var xml = HostingEnvironment.MapPath("~/bin/YAEP.WMS.API.xml");
                    if (!string.IsNullOrEmpty(xml) && File.Exists(xml)) c.IncludeXmlComments(xml);
                    // 動作式路由下同名 action 多載(如 GET/POST 同名、參數多載)會撞路徑 → 取第一個描述。
                    c.ResolveConflictingActions(apiDescriptions => apiDescriptions.First());
                    // 同名型別(不同 namespace 的 Model)避免 schemaId 衝突。
                    c.UseFullTypeNameInSchemaIds();
                    c.DescribeAllEnumsAsStrings();
                })
                .EnableSwaggerUi(c =>
                {
                    // 讓 UI 的 api_key 欄位以 Authorization header 送出(搭配上方 ApiKey 定義)。
                    c.EnableApiKeySupport("Authorization", "header");
                    c.DocumentTitle("YAEP WMS API 文件");
                });
        }
    }
}
