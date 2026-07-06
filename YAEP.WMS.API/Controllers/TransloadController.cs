using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Transactions;
using System.Web.Http;
using System.Web.Http.Cors;
using YAEP.Core.Item.Constants;
using YAEP.Core.Item.Models;
using YAEP.Core.Party.Constants;
using YAEP.Package.BLL.Extensions;
using YAEP.Package.Constants;
using YAEP.Package.Models;
using YAEP.WMS.Api.Code;
using YAEP.WMS.Cache.Redis;   // DrKnowAll 統一走 Redis(行內層 MemoryStorage 已棄用)
using YAEP.WMS.API.Models;
using YAEP.WMS.API.Models.Request;
using YAEP.WMS.API.Models.Response;
using YAEP.WMS.Constant.Enums;
using YAEP.WMS.Controllers.Api.Attributes;
using YAEP.WMS.Interfaces;
using YAEP.WMS.Model;

namespace YAEP.WMS.API.Controllers
{
    /// <summary>
    /// Transload 對外整合 API。
    /// route root 統一為 /api/Transload/{Action}（慣例路由，見 WebApiConfig）。
    /// 原則：facade 門面——能包既有 BLL 邏輯就包，回應一律包成標準 APIResult&lt;T&gt;（資料在 Data）。
    /// 客戶識別統一用 CustomerPartyName（= Party.ID = T2 S_Client.ID），內部以 getCustomer 解析成 UID。
    /// 共用解析 helper（getGroupsByUser / getDefaultGroupUID / getCustomer）見 AbstractApiController。
    /// </summary>
    [EnableCors(origins: "*", headers: "Content-Type, Accept, Authorization", methods: "GET, POST, PUT, DELETE", SupportsCredentials = false)]
    [Authentication]
    [ConnectionLog]
    public class TransloadController : AbstractApiController
    {
        /// <summary>語系化訊息(依 Resource.Culture，由 Global.asax 依 Accept-Language 設定)。args 有給則套 string.Format。</summary>
        private static string L(string key, params object[] args)
        {
            var s = YAEP.WMS.Language.Resources.Resource.ResourceManager.GetString(key, YAEP.WMS.Language.Resources.Resource.Culture) ?? key;
            return (args != null && args.Length > 0) ? string.Format(s, args) : s;
        }

        /// <summary>
        /// 單一共用 Token 無法識別實際操作者 → 以前端傳的 createdBy 覆寫「本請求」的 auth 帳號。
        /// 因所有記錄 CreatedBy/ModifiedBy/log 皆讀 AuthProvider.GetAuthenticationInfo().Account，
        /// 覆寫後本請求所有寫入(Manifest/BOL/Vessel/WorkOrder/Ticket/Payload/Log，含合併的 PickAll)都掛操作者。
        /// **務必在 InitDIRoot() 之前呼叫**(DIRoot 會帶入此 auth 組裝下游)。只影響本請求。
        /// </summary>
        private void OverrideOperator(string createdBy)
        {
            if (string.IsNullOrWhiteSpace(createdBy)) return;
            var auth = this.GetAuthenticationInfo();
            if (auth != null) auth.Account = createdBy;
        }

        /// <summary>
        /// 客戶下拉清單。依 token 使用者所屬群組過濾，只回類別為 Customer 的 Party。
        /// 對應既有 CustomerController.GetCustomerList，回應包成標準 APIResult&lt;T&gt;。
        /// </summary>
        /// <param name="requestModel">查詢條件（皆選填）：UID / ID（客戶代碼）/ Company（客戶名稱）</param>
        [HttpGet]
        [ActionName("GetCustomerList")]
        public IHttpActionResult GetCustomerList([FromUri] CustomerSearchRequestModel requestModel)
        {
            try
            {
                // 無所屬群組直接回查無資料
                var groupUIDs = this.getGroupsByUser();
                if ((groupUIDs?.Count() ?? 0) == 0)
                {
                    return base.GetDataNotFoundResult();
                }

                var manager = this.GetPartyFactory().CreatePartyManager();
                var parameters = this.GetPartyFactory().CreatePartyParameter();
                parameters.PartyTypeCategory = PartyTypeCategories.Customer;
                parameters.ListOfGroupUID.AddRange(groupUIDs);

                if (requestModel != null)
                {
                    parameters.UID = requestModel.UID;
                    parameters.ID = requestModel.ID;
                    parameters.Name = requestModel.Company;
                }

                var result = manager.GetParties(parameters);

                if (result.Success)
                {
                    var apiResult = base.GetSuccessResult(result.Content);
                    return base.Json(apiResult);
                }
                else
                {
                    return base.GetDataNotFoundResult();
                }
            }
            catch (Exception ex)
            {
                return base.GetFailureResult(-1, ex.Message);
            }
        }

        /// <summary>
        /// 倉庫下拉清單。回該 token 使用者群組內、狀態 &gt; Inactive 的倉庫。
        /// 對應既有 ThirdPartyController.GetWarehouseList，差別在回應改成標準 APIResult&lt;T&gt;。
        /// </summary>
        /// <param name="customerPartyName">客戶代碼（選填，預留參數）；目前不參與過濾，客戶↔倉庫關聯定義後再實作（見 Task #2）。</param>
        [HttpGet]
        [ActionName("GetWarehouseList")]
        public IHttpActionResult GetWarehouseList([FromUri] string customerPartyName = null)
        {
            try
            {
                InitDIRoot();
                using (var _instance = this.DIContainer.WarehouseFactory.CreateWarehouseManger().WarehouseManager)
                {
                    var result = _instance.GetThirdPartyWarehouseNameList();
                    if (result.Success)
                    {
                        var apiResult = base.GetSuccessResult(result.Content);
                        return base.Json(apiResult);
                    }
                    else
                    {
                        return base.GetFailureResult(-1, result.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                return base.GetFailureResult(-1, ex.Message);
            }
        }

        /// <summary>
        /// SKU 查詢（取 DrKnowAll 產品快取，依客戶 + keyword 過濾）。UI 規格：§7.1.1。
        /// 回 { UID, ID, Name, CustomerUID, Packages:[{PackageUID, UOM_ID, UOM_Name, QtyPerPackage}] }。
        /// [主線移轉 2026-06-04] 採分支版：customerUID(Guid) 直接給、keyword 選填、Packages 含 QtyPerPackage/PackageUID。
        /// QtyPerPackage = 沿子節點鏈累乘 child.Quantity（Pallet→Box→Each）。無包裝定義則回空清單（不假造 Each）。
        /// </summary>
        [HttpGet]
        [ActionName("GetProducts")]
        public IHttpActionResult GetProducts([FromUri] Guid? customerUID, [FromUri] string keyword = null)
        {
            var kw = (keyword ?? "").Trim().ToLower();
            var products = YAEP.WMS.Cache.Redis.DrKnowAll.GetProduct()
                .Where(p => p.Status > 0)                 // 只回啟用中品項(Status>0)
                .Where(p => !customerUID.HasValue || p.CustomerUID == customerUID.Value)
                .Where(p => kw == "" || (p.ID ?? "").ToLower().Contains(kw) || (p.Name ?? "").ToLower().Contains(kw))
                .OrderBy(p => p.ID)
                .ToList();

            // 真實 UOM 包裝：YAEP_Package.Quantity = 該單位每 1 個父單位內含幾個；某層的 Each 換算量 = 沿子節點鏈累乘 child.Quantity。
            var pkgByItem = YAEP.WMS.Cache.Redis.DrKnowAll.GetPackage()
                .Where(g => g != null && g.Status > 0)    // 只取啟用中的包裝定義
                .GroupBy(g => g.ItemUID)
                .ToDictionary(g => g.Key, g => g.ToList());

            var data = products.Select(p =>
            {
                var nodes = pkgByItem.ContainsKey(p.UID) ? pkgByItem[p.UID] : null;
                var packages =
                    (nodes != null && nodes.Count > 0)
                    ? nodes.Select(n =>
                        {
                            int qtyPer = 1;
                            var cur = n;
                            while (true)
                            {
                                var child = nodes.FirstOrDefault(x => x.ParentUID == cur.UID);
                                if (child == null) break;
                                qtyPer *= (child.Quantity <= 0 ? 1 : child.Quantity);
                                cur = child;
                            }
                            var uomName = !string.IsNullOrEmpty(n.UomName) ? n.UomName : (YAEP.WMS.Cache.Redis.DrKnowAll.GetPackageUom(n.UOM)?.Name ?? "Each");
                            return new { PackageUID = (Guid?)n.UID, UOM_ID = uomName, UOM_Name = uomName, QtyPerPackage = qtyPer };
                        })
                        .GroupBy(x => x.UOM_ID).Select(g => g.First())   // 同名 UOM 去重
                        .OrderByDescending(x => x.QtyPerPackage)
                        .ToList()
                    // 無包裝定義時不假造 Each；回空清單，UOM 下拉只反映真實設定。
                    : new[] { new { PackageUID = (Guid?)null, UOM_ID = "Each", UOM_Name = "Each", QtyPerPackage = 1 } }.Take(0).ToList();
                return new { p.UID, p.ID, p.Name, p.CustomerUID, Packages = packages };
            }).ToList();
            return this.Json(this.GetSuccessResult(data));
        }

        /// <summary>
        /// UOM 列表（DrKnowAll 包裝 UOM 快取，供前端 StorageUOM 等下拉）。回 { UID, ID, Name }。
        /// </summary>
        [HttpGet]
        [ActionName("GetUomList")]
        public IHttpActionResult GetUomList()
        {
            var data = (YAEP.WMS.Cache.Redis.DrKnowAll.GetPackageUom() ?? Enumerable.Empty<YAEP.WMS.Cache.Models.PackageUomCacheModel>())
                .Where(u => u != null && u.Status > 0)
                .OrderBy(u => u.Name)
                .Select(u => new { u.UID, u.ID, u.Name })
                .ToList();
            return this.Json(this.GetSuccessResult(data));
        }

        /// <summary>
        /// 新增 SKU。以最小輸入（Sku + CustomerPartyName）建立產品本體（綁定客戶），並自動建立預設三層巢狀包裝 PALLET→BOX→EACH。
        /// 對應既有 ProductController.AddProduct + 包裝建立流程；回應標準 APIResult&lt;T&gt;。
        /// </summary>
        /// <param name="request">Sku（產品代碼）/ CustomerPartyName（客戶代碼 = Party.ID）</param>
        [HttpPost]
        [ActionName("AddProduct")]
        public IHttpActionResult AddProduct([FromBody] TransloadAddProductRequestModel request)
        {

            if (request == null || String.IsNullOrWhiteSpace(request.Sku))
            {
                return base.GetFailureResult(-1, L("COMMON_INCORRECT_PARAMETERS"));
            }
            if (String.IsNullOrWhiteSpace(request.CustomerPartyName))
            {
                return base.GetFailureResult(-1, L("COMMON_INCORRECT_PARAMETERS"));
            }

            try
            {
                InitDIRoot();
                var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
                var sku = request.Sku.Trim();
                var customerPartyName = request.CustomerPartyName.Trim();
                // 1. GroupUID = token 使用者「公司層」群組(產品須掛公司層，不可用 getDefaultGroupUID 否則會掛到 team 層)
                var groupUID = this.getCompanyGroupUID();
                if (groupUID == Guid.Empty)
                {
                    return base.GetFailureResult(-1, L("TRANSLOAD_NO_GROUP"));
                }

                // 2. 解析客戶（同群組）：找不到 / 多筆 → 失敗
                var partyManager = this.GetPartyFactory().CreatePartyManager();
                var partyParams = this.GetPartyFactory().CreatePartyParameter();
                partyParams.PartyTypeCategory = PartyTypeCategories.Customer;
                partyParams.ListOfGroupUID.Add(groupUID);
                partyParams.ID = customerPartyName;
                var partyResult = partyManager.GetParties(partyParams);
                var customers = (partyResult.Success ? partyResult.Content : null)?.ToList();
                if (customers == null || customers.Count == 0)
                {
                    return base.GetFailureResult(-1, L("MANIFEST_ORDER_ALLOCATED_NOT_FIND_CUSTOMERUID"));
                }
                if (customers.Count > 1)
                {
                    return base.GetFailureResult(-1, L("TRANSLOAD_CUSTOMER_NOT_UNIQUE"));
                }
                var customerUID = customers[0].UID;

                // 3. 取分類（該群組第一筆）
                var itemFactory = FactoryUtils.GetItemFactory(this.GetAuthenticationInfo());
                var itemManager = itemFactory.CreateItemManager();
                var categoryParameters = itemFactory.CreateItemCategoryParameters();
                categoryParameters.GroupUID = groupUID;
                var categoryResult = itemManager.GetCategories(categoryParameters);
                var category = (categoryResult.Success ? categoryResult.Content : null)?.FirstOrDefault();
                if (category == null)
                {
                    return base.GetFailureResult(-1, L("TRANSLOAD_NO_CATEGORY"));
                }
                var categoryUID = category.UID;

                // 4. 重複檢查：同群組 + 同 SKU + 同客戶
                bool exists = YAEP.WMS.Cache.Redis.DrKnowAll.GetProduct().Any(o =>
                    o.GroupUID == groupUID
                    && !String.IsNullOrEmpty(o.ID) && o.ID.Equals(sku, StringComparison.OrdinalIgnoreCase)
                    && o.CustomerUID == customerUID);
                if (exists)
                {
                    return base.GetFailureResult(-1, L("TRANSLOAD_PRODUCT_EXIST"));
                }

                // 4.5 包裝結構前置防呆（pre-flight）：在建立任何資料前先驗自訂包裝。
                // 為何前移：本機開發 IsLocal=true 不開交易(無 MSDTC)，若等到 createCustomPackages 才擋，
                // 先建好的 Item 不會回滾 → 留下「有品項、無包裝」孤兒污染下拉。純資料驗證不該依賴交易回滾。
                // 規則：每層 UOM 不可為 null/空、且跨層不可重複（重複會讓收貨依 UOM 反查包裝不確定）。
                if (request.Packages != null && request.Packages.Count > 0)
                {
                    var reqUoms = request.Packages.Where(p => p != null).Select(p => p.UOM).ToList();
                    if (reqUoms.Count != request.Packages.Count
                        || reqUoms.Any(u => u == Guid.Empty)
                        || reqUoms.Distinct().Count() != reqUoms.Count)
                    {
                        return base.GetFailureResult(-1, L("PRODUCT_ADD_PACKAGE_FAIL"));
                    }
                }

                // 5~7. 建立產品本體 + 版本 + 三層包裝（同一交易，任一失敗整批 rollback）
                // 交易啟用由 Web.config 旗標 YAEP.WMS.API.IsLocal 控制：
                //   true → 本機開發（無 MSDTC），不開交易；false 或未設定 → 啟動 TransactionScope（staging/正式）。
                // 提早 return 會走 finally Dispose 但未 Complete → 整批 rollback。
                var itemUID = Guid.NewGuid();
                bool isLocal = bool.TryParse(ConfigurationManager.AppSettings["YAEP.WMS.API.IsLocal"], out var parsed) && parsed;
                TransactionScope scope = !isLocal ? new TransactionScope() : null;
                try
                {
                    var item = new ItemModel
                    {
                        UID = itemUID,
                        GroupUID = groupUID,
                        ID = sku,
                        Name = sku,
                        Status = (int)ItemStatus.Active,
                        Type = 1,
                    };
                    var properties = new List<ItemPropertiesModel>
                    {
                        new ItemPropertiesModel
                        {
                            ItemUID = itemUID,
                            DataType = (int)ItemDataTypes.STRING,
                            Name = "CustomerUID",
                            Value = customerUID.ToString(),
                        },
                    };

                    var createResult = itemManager.Create(item, properties, categoryUID);
                    if (!createResult.Success)
                    {
                        return base.GetFailureResult(-1, L("PRODUCT_ADD_ITEM_FAIL"));
                    }

                    // 包裝版本
                    var versionManager = FactoryUtils.GetPackageFactory(this.GetAuthenticationInfo())
                        .CreatePackageVersionManager(new VersionSerialNumberGenerator(base.DIContainer.GetSequenceAgent()));
                    var versionResult = versionManager.AddPackageVersion(itemUID, sku);
                    if (!versionResult.Success)
                    {
                        return base.GetFailureResult(-1, L("PRODUCT_ADD_PACKAGE_VERSION_FAIL"));
                    }
                    var versionUID = versionResult.Content;
                    // 將新版本放進版本快取（比照既有 handlePackageVersion），避免後續包裝快取取不到版本
                    YAEP.WMS.Cache.Redis.DrKnowAll.RefreshPackageVersion(versionUID);

                    // 包裝：有帶自訂結構(Packages，外→內)就照它建；否則建預設三層 PALLET → BOX → EACH。
                    bool pkgOk = (request.Packages != null && request.Packages.Count > 0)
                        ? this.createCustomPackages(itemUID, versionUID, request.Packages)
                        : this.createDefaultPackages(itemUID, versionUID);
                    if (!pkgOk)
                    {
                        return base.GetFailureResult(-1, L("PRODUCT_ADD_PACKAGE_FAIL"));
                    }

                    scope?.Complete();
                }
                finally
                {
                    scope?.Dispose();
                }

                // 刷新快取（資料已建立；快取刷新採 best-effort，失敗不影響已建立資料）
                try
                {
                   // DrKnowAll.RefreshProductCategoryRelation(itemUID);
                    // Item 
                   // DrKnowAll.RefreshProduct(itemUID, isRefreshProductCategory: true, isRefreshProductCategoryRelation: true);
                    // Package
                   // DrKnowAll.RefreshPackageByItem(itemUID, isRefreshPackageUOM: true, isRefreshPackageVersion: true);

                    // ⚠ 以上 DrKnowAll = API 行內層(MemoryStorage，供本 controller GetProducts 讀)；
                    //   ReloadProductPackageCache 是從「Redis」重建 → 需另刷 Redis 層，否則 BLL 收貨流程讀不到新品。
                    //   (ProductController 之所以能 work，是它 using YAEP.WMS.Cache.Redis，DrKnowAll 本身就是 Redis 版)
                    YAEP.WMS.Cache.Redis.DrKnowAll.RefreshProductCategoryRelation(itemUID);
                    YAEP.WMS.Cache.Redis.DrKnowAll.RefreshProduct(itemUID, isRefreshProductCategory: true, isRefreshProductCategoryRelation: true);
                    YAEP.WMS.Cache.Redis.DrKnowAll.RefreshPackageByItem(itemUID, isRefreshPackageUOM: true, isRefreshPackageVersion: true);
                    _instance.ReloadProductPackageCache();
                }
                catch { /* 快取刷新失敗忽略，下次重載會補上 */ }

                // 回傳剛建的包裝(與 GetProducts 同形狀 {PackageUID,UOM_ID,UOM_Name,QtyPerPackage})，
                // 讓前端「+新增 SKU」可直接拿到 PackageUID，不必再等 GetProducts 快取/refetch。
                var pkgNodes = (YAEP.WMS.Cache.Redis.DrKnowAll.GetPackageByItem(itemUID) ?? Enumerable.Empty<YAEP.WMS.Cache.Models.PackageCacheModel>())
                    .Where(p => p != null && p.Status > 0).ToList();
                var packages = pkgNodes.Select(n =>
                {
                    int qtyPer = 1; var cur = n;
                    while (true)
                    {
                        var child = pkgNodes.FirstOrDefault(z => z.ParentUID == cur.UID);
                        if (child == null) break;
                        qtyPer *= (child.Quantity <= 0 ? 1 : child.Quantity);
                        cur = child;
                    }
                    var uomName = !string.IsNullOrEmpty(n.UomName) ? n.UomName : "Each";
                    return new { PackageUID = (Guid?)n.UID, UOM_ID = uomName, UOM_Name = uomName, QtyPerPackage = qtyPer };
                })
                .GroupBy(z => z.UOM_ID).Select(g => g.First())
                .OrderByDescending(z => z.QtyPerPackage).ToList();

                var data = new
                {
                    ItemUID = itemUID,   // 前端 saveNewItem 讀 data.ItemUID
                    UID = itemUID,       // 與 GetProducts 產品形狀一致
                    GroupUID = groupUID,
                    ID = sku,
                    Name = sku,
                    CustomerUID = customerUID,
                    Status = (int)ItemStatus.Active,
                    Type = 1,
                    Packages = packages,
                };
                return base.Json(base.GetSuccessResult(data));
            }
            catch (Exception ex)
            {
                return base.GetFailureResult(-1, ex.Message);
            }
        }

        /// <summary>
        /// Transload 列表共用：token 使用者群組(公司層)內所有產品對應的「合法客戶 UID 集合」。
        /// 供三支列表 API 擋越權(只能查自己群組的客戶)。回 null 表示使用者無任何群組(應擋下)。
        /// </summary>
        private HashSet<Guid> GetAllowedCustomerUIDs()
        {
            var userGroups = new HashSet<Guid>(this.getGroupsByUser() ?? Enumerable.Empty<Guid>());
            if (userGroups.Count == 0) return null;
            var products = YAEP.WMS.Cache.Redis.DrKnowAll.GetProduct();
            return new HashSet<Guid>(products
                .Where(p => p != null && userGroups.Contains(p.GroupUID))
                .Select(p => p.CustomerUID).Distinct());
        }

        /// <summary>
        /// Transload 列表共用：解析 customer/warehouse 清單（同時相容「舊版單值」與「新版多選 array」兩種前端）。
        /// customer：有帶 → 與「使用者群組內客戶」取交集(擋越權)；未帶(舊版 ALL) → 用群組全部客戶。
        /// warehouse：有帶 → 用指定；未帶(舊版 ALL) → 用所有倉(等於不過濾)。
        /// 兩者皆不強制必填(必填由新版前端 UI 把關)；customer 交集後全空(全部越權)才擋下。通過回 true。
        /// </summary>
        private bool TryResolveTransloadFilter(List<Guid> customerUIDs, List<Guid> warehouseUIDs, out List<Guid> resolvedCustomerUIDs, out List<Guid> resolvedWarehouseUIDs, out IHttpActionResult error)
        {
            resolvedCustomerUIDs = null;
            resolvedWarehouseUIDs = null;
            error = null;
            var allowed = GetAllowedCustomerUIDs();
            if (allowed == null)
            {
                error = base.GetFailureResult(-1, L("TRANSLOAD_NO_GROUP"));
                return false;
            }
            // customer：有帶 → 與群組客戶取交集(越權過濾)；未帶(舊版 ALL) → 群組全部客戶。
            var cust = (customerUIDs ?? new List<Guid>()).Where(c => c != Guid.Empty).Distinct().ToList();
            resolvedCustomerUIDs = cust.Count > 0 ? cust.Where(c => allowed.Contains(c)).ToList() : allowed.ToList();
            if (resolvedCustomerUIDs.Count == 0)
            {
                error = base.GetFailureResult(-1, "Customer is not allowed for the current user.");
                return false;
            }
            // warehouse：有帶 → 用指定；未帶(舊版 ALL) → 所有倉(等於不過濾)。
            var wh = (warehouseUIDs ?? new List<Guid>()).Where(w => w != Guid.Empty).Distinct().ToList();
            if (wh.Count > 0)
            {
                resolvedWarehouseUIDs = wh;
            }
            else
            {
                var allWh = YAEP.WMS.Cache.Redis.DrKnowAll.GetWarehouse();
                resolvedWarehouseUIDs = allWh == null
                    ? new List<Guid>()
                    : allWh.Where(x => x != null).Select(x => x.UID).Distinct().ToList();
            }
            return true;
        }

        /// <summary>
        /// 入庫列表（Inbound）。分支契約：[FromBody] ManifestSearchParameters { Customer(uid), manifestref }；Type 固定 Inbound。
        /// 薄門面：base list + 聚合 + 客戶/倉名 + aging 全在 BLL(IOrderManager.GetTransloadInboundManifestList)、聚合 raw SQL 在 DAL。
        /// </summary>
        [HttpPost]
        [ActionName("GetManifestList")]
        public IHttpActionResult GetManifestList([FromBody] ManifestSearchParameters parameters)
        {
            InitDIRoot();
            parameters = parameters ?? new ManifestSearchParameters();
            // 相容單值(舊版 Customer/WarehouseUID)與多選 array(新版 CustomerList/Warehouse)：兩者合併，由 helper 解析。
            var custIn = new List<Guid>();
            if (parameters.CustomerList != null) custIn.AddRange(parameters.CustomerList.Where(x => x.HasValue).Select(x => x.Value));
            if (parameters.Customer.HasValue) custIn.Add(parameters.Customer.Value);
            var whIn = new List<Guid>();
            if (parameters.Warehouse != null) whIn.AddRange(parameters.Warehouse.Where(x => x.HasValue).Select(x => x.Value));
            if (parameters.WarehouseUID.HasValue) whIn.Add(parameters.WarehouseUID.Value);
            if (!TryResolveTransloadFilter(custIn, whIn, out var resolvedCust, out var resolvedWh, out var filterError)) return filterError;
            var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
            var rs = _instance.GetTransloadInboundManifestList(resolvedCust, resolvedWh, parameters.manifestref);
            if (rs.Success) return this.Json(this.GetSuccessResult(rs.Content));
            return this.GetFailureResult(-1, rs.Message);
        }

        /// <summary>
        /// 收貨單唯讀明細（供 Inbound 頁「檢視明細」）。依櫃(Vessel.RefNo) 分組，列每櫃 + SKU/數量/UOM/Loading/Stackable。
        /// 薄門面：商業邏輯在 BLL(IOrderManager.GetManifestDetail)、DB 查詢在 DAL(TransloadReadRepository)。
        /// </summary>
        [HttpGet]
        [ActionName("GetManifestDetail")]
        public IHttpActionResult GetManifestDetail([FromUri] string refNo)
        {
            InitDIRoot();
            var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
            var rs = _instance.GetManifestDetail(refNo);
            if (rs.Success) return this.Json(this.GetSuccessResult(rs.Content));
            return this.GetFailureResult(-1, rs.Message);
        }

        /// <summary>
        /// 收貨單(RefNo)的貨出庫狀況（Inbound detail Tab2）：依出貨單(ShipOrderNo)+SKU 彙總已出件數(含 Carrier/Tracking/出貨日)。
        /// 薄門面：追蹤鏈與彙總在 BLL/DAL。
        /// </summary>
        [HttpGet]
        [ActionName("GetManifestOutboundStatus")]
        public IHttpActionResult GetManifestOutboundStatus([FromUri] Guid manifestUID)
        {
            InitDIRoot();
            var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
            var rs = _instance.GetManifestOutboundStatus(manifestUID);
            if (rs.Success) return this.Json(this.GetSuccessResult(rs.Content));
            return this.GetFailureResult(-1, rs.Message);
        }

        /// <summary>
        /// 收貨原始明細（Inbound detail Tab1）：依 manifestUID 取收量資料(WorkOrder_Payload)，出清後仍顯示櫃/SKU。
        /// 與 GetManifestDetail(在庫，供 Outbound 來源)分流。
        /// </summary>
        [HttpGet]
        [ActionName("GetManifestReceivedDetail")]
        public IHttpActionResult GetManifestReceivedDetail([FromUri] Guid manifestUID)
        {
            InitDIRoot();
            var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
            var rs = _instance.GetManifestReceivedDetail(manifestUID);
            if (rs.Success) return this.Json(this.GetSuccessResult(rs.Content));
            return this.GetFailureResult(-1, rs.Message);
        }

        /// <summary>
        /// 結算回寫（T2 → WMS，S2S）：批次以 VesselManifestUID 為計費 key upsert 結算歷程（幂等鍵 vm+SettledDate）。
        /// WMS 當下計算 OnhandAtSettle 並 denorm 客戶/倉/料；SettledAmount/SourceRef 由 T2 帶。
        /// 回每筆 { VesselManifestUID, Onhand, Success, Message }。CreatedBy 覆寫本請求操作者。
        /// </summary>
        [HttpPost]
        [ActionName("UpsertSettlement")]
        public IHttpActionResult UpsertSettlement([FromBody] TransloadUpsertSettlementRequest request)
        {
            if (request == null || request.Settlements == null || request.Settlements.Count == 0)
                return this.GetFailureResult(-1, L("COMMON_INCORRECT_PARAMETERS"));
            OverrideOperator(request.CreatedBy);   // 用操作者帳號覆寫本請求 auth(須在 InitDIRoot 前)
            InitDIRoot();
            var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
            var rs = _instance.UpsertSettlements(request.Settlements);
            if (rs.Success)
            {
                return this.Json(this.GetSuccessResult(rs.Content));
            }
            return this.GetFailureResult(-1, rs.Message);
        }

        /// <summary>
        /// 作廢結算（T2 刪發票，S2S）：依 SourceRef（建議＝發票 UID）把該發票所有結算列軟刪（Status=0）。
        /// 因 aging 皆以 Status&gt;0 過濾，作廢後相關 vm 的 aging 自動退回上一次有效結算 / ReceivedDate。回 { SourceRef, VoidedCount }。
        /// </summary>
        [HttpPost]
        [ActionName("VoidSettlement")]
        public IHttpActionResult VoidSettlement([FromBody] TransloadVoidSettlementRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.SourceRef))
                return this.GetFailureResult(-1, L("COMMON_INCORRECT_PARAMETERS"));
            OverrideOperator(request.CreatedBy);   // 操作者覆寫本請求 auth(須在 InitDIRoot 前)
            InitDIRoot();
            var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
            var rs = _instance.VoidSettlement(request.SourceRef);
            if (rs.Success) return this.Json(this.GetSuccessResult(rs.Content));
            return this.GetFailureResult(-1, rs.Message);
        }

        /// <summary>
        /// Inbound Detail「Inventory」Tab：依 manifestUID 列每 VesselManifest 的 Item#/UOM/Onhand/未結算 AgingDays/
        /// 已結算天數/已結算 StorageFee/最晚結算日/Pallet 尺寸。前端用尺寸+起迄日+已結算天數呼叫 T2 算「預估 StorageFee」。
        /// </summary>
        [HttpGet]
        [ActionName("GetManifestInventory")]
        public IHttpActionResult GetManifestInventory([FromUri] Guid manifestUID)
        {
            InitDIRoot();
            var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
            var rs = _instance.GetManifestInventory(manifestUID);
            if (rs.Success) return this.Json(this.GetSuccessResult(rs.Content));
            return this.GetFailureResult(-1, rs.Message);
        }

        /// <summary>
        /// 倉儲結算 Summary（T2 storage settle 頁 ① Summary tab）：跨 manifest 每 VesselManifest(計費 key) 一列，
        /// 以 SettleDate(結算日，空=今天，可回溯) 為準的在庫/AgingDays/結算彙總。只列還沒結算完的列。
        /// Customer 空=token 群組全部客戶(有帶則越權交集)；Warehouse 空=token 群組所屬倉；ManifestUIDs 空=不過濾。
        /// 費用(Rate/Free Days/金額)由 T2 端算，本 API 只給量與日期。
        /// </summary>
        [HttpPost]
        [ActionName("GetStorageSummary")]
        public IHttpActionResult GetStorageSummary([FromBody] TransloadStorageSummaryRequest request)
        {
            InitDIRoot();
            request = request ?? new TransloadStorageSummaryRequest();
            if (!TryResolveTransloadFilter(request.CustomerUIDs, request.WarehouseUIDs, out var cust, out var wh, out var filterError)) return filterError;
            // Warehouse 空時本 API 語意=「token 群組所屬倉」(WMS_Warehouse.GroupUID ∈ 使用者群組)，
            // 覆蓋 helper 的「全部倉」預設(其他列表 API 維持原語意)。
            if ((request.WarehouseUIDs?.Count(w => w != Guid.Empty) ?? 0) == 0)
            {
                wh = YAEP.WMS.Cache.Redis.DrKnowAll.GetWarehouse(this.getGroupsByUser())
                    .Select(x => x.UID).Distinct().ToList();
                if (wh.Count == 0) return base.GetFailureResult(-1, "No warehouse belongs to the current user groups.");
            }
            var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
            var rs = _instance.GetStorageSummary(cust, wh, request.ManifestUIDs, request.SettleDate);
            if (rs.Success) return this.Json(this.GetSuccessResult(rs.Content));
            return this.GetFailureResult(-1, rs.Message);
        }

        /// <summary>
        /// 倉儲結算 Daily Detail（T2 storage settle 頁 ② Daily Detail tab）：以 inbound 收貨單角度，
        /// 每產品(VesselManifest，前端下拉)回 Daily[](計費起算日~結算日 逐日在庫) + Outbound[](出貨事件，
        /// 獨立資料集，前端以 VesselManifestUID+Date 關聯合併)。settleDate 空=今天，可回溯。費用由 T2 rate 逐日計算。
        /// </summary>
        [HttpGet]
        [ActionName("GetStorageDailyEvents")]
        public IHttpActionResult GetStorageDailyEvents([FromUri] Guid manifestUID, [FromUri] DateTime? settleDate = null)
        {
            InitDIRoot();
            var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
            var rs = _instance.GetStorageDailyEvents(manifestUID, settleDate);
            if (rs.Success) return this.Json(this.GetSuccessResult(rs.Content));
            return this.GetFailureResult(-1, rs.Message);
        }

        /// <summary>
        /// 某料在各櫃/儲位的在庫明細（Inventory 頁主從展開）。薄門面：DB 查詢在 DAL、組裝在 BLL。
        /// </summary>
        [HttpGet]
        [ActionName("GetInventoryContainers")]
        public IHttpActionResult GetInventoryContainers([FromUri] Guid itemUID, [FromUri] Guid? warehouseUID = null, [FromUri] Guid? packageUID = null)
        {
            InitDIRoot();
            var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
            var rs = _instance.GetInventoryContainers(itemUID, warehouseUID, packageUID);
            if (rs.Success) return this.Json(this.GetSuccessResult(rs.Content));
            return this.GetFailureResult(-1, rs.Message);
        }

        /// <summary>
        /// 庫存異動歷程（Inventory detail「出貨歷程/異動歷程」分頁）：某料在各櫃的收貨/上架/出貨等異動。
        /// 薄門面：DB 查詢在 DAL(GetPayloadHistory)；此處加 ActionName(Type 轉動作名)。
        /// </summary>
        [HttpGet]
        [ActionName("GetPayloadHistory")]
        public IHttpActionResult GetPayloadHistory([FromUri] Guid itemUID, [FromUri] Guid? warehouseUID = null, [FromUri] Guid? packageUID = null)
        {
            InitDIRoot();
            var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
            var rs = _instance.GetPayloadHistory(itemUID, warehouseUID, packageUID);
            if (!rs.Success) return this.GetFailureResult(-1, rs.Message);
            var data = (rs.Content ?? Enumerable.Empty<ITransloadPayloadHistoryRow>()).Select(h => new
            {
                CreatedOn = h.CreatedOn.HasValue ? h.CreatedOn.Value.ToString("yyyy-MM-dd HH:mm") : null,
                h.Type,
                ActionName = payloadTxName(h.Type),
                ConNo = h.ConNo,
                FromPackage = h.FromPackage,
                ToPackage = h.ToPackage,
                FromSlot = h.FromSlot,
                ToSlot = h.ToSlot,
                Qty = h.Qty,
                h.Description,
            }).ToList();
            return this.Json(this.GetSuccessResult(data));
        }

        /// <summary>WMS_Payload_TransactionLog.Type → 動作顯示名（1102100=收貨/1102200=上架/1102400=出貨）；未知碼回原碼字串。</summary>
        private static string payloadTxName(int type)
        {
            switch (type)
            {
                case 1102100: return "Receiving";
                case 1102200: return "Putaway";
                case 1102400: return "Outbound";
                default: return type.ToString();
            }
        }

        /// <summary>
        /// 出貨單唯讀明細（供 Outbound 頁「檢視明細」）：該出貨實際揀出的 SKU/數量。薄門面：DB 查詢在 DAL、組裝在 BLL。
        /// </summary>
        [HttpGet]
        [ActionName("GetShipmentDetail")]
        public IHttpActionResult GetShipmentDetail([FromUri] string refNo)
        {
            InitDIRoot();
            var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
            var rs = _instance.GetShipmentDetail(refNo);
            if (rs.Success) return this.Json(this.GetSuccessResult(rs.Content));
            return this.GetFailureResult(-1, rs.Message);
        }

        /// <summary>
        /// 出貨單列表（Outbound）。分支契約：InventorySearchParameters { CustomerUID, WarehouseUID }。
        /// 薄門面：DB 查詢(TOP 500 + 已揀出量) 在 DAL、客戶名/組裝在 BLL。依賴 WMS_BOL.TrackingNumber 欄。
        /// </summary>
        [HttpPost]
        [ActionName("GetShipmentList")]
        public IHttpActionResult GetShipmentList(InventorySearchParameters parameters)
        {
            InitDIRoot();
            parameters = parameters ?? new InventorySearchParameters();
            // 相容單值(舊版 CustomerUID/WarehouseUID)與多選 array(新版 CustomerUIDs/WarehouseUIDs)：兩者合併，由 helper 解析。
            var custIn = new List<Guid>();
            if (parameters.CustomerUIDs != null) custIn.AddRange(parameters.CustomerUIDs);
            if (parameters.CustomerUID.HasValue) custIn.Add(parameters.CustomerUID.Value);
            var whIn = new List<Guid>();
            if (parameters.WarehouseUIDs != null) whIn.AddRange(parameters.WarehouseUIDs);
            if (parameters.WarehouseUID.HasValue) whIn.Add(parameters.WarehouseUID.Value);
            if (!TryResolveTransloadFilter(custIn, whIn, out var resolvedCust, out var resolvedWh, out var filterError)) return filterError;
            var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
            var rs = _instance.GetShipmentList(resolvedCust, resolvedWh);
            if (rs.Success) return this.Json(this.GetSuccessResult(rs.Content));
            return this.GetFailureResult(-1, rs.Message);
        }

        /// <summary>
        /// 建立收貨(Transload)。一支到 onhand：生成 Manifest/BOL/每櫃 Vessel(含容器 5 欄) + 系統產 SSCC pallet barcode
        /// (落 WMS_WorkOrder_Pod) → auto-assign → 內部完成收貨(WMS_PayLoad Stock + Inventory)。每行帶 PackageUID(精確包裝版本)。
        /// [主線移轉 2026-06-04] 自分支 copy；前端打此 action 名。原主線同邏輯 Receiving 已停用，移至檔尾 #region Legacy code。
        /// </summary>
        /// <param name="request">CustomerPartyName / Containers[ConNo+5容器屬性 + Items{Sku/EnterQty/PackageUID}]</param>
        [HttpPost]
        [ActionName("ReceivingByTransload")]
        public IHttpActionResult ReceivingByTransload([FromBody] TransloadReceivingRequestModel request)
        {
            try
            {
                OverrideOperator(request?.CreatedBy);   // 用操作者帳號覆寫本請求 auth(須在 InitDIRoot 前)
                InitDIRoot();
                if (request == null) return this.GetFailureResult(-1, L("TRANSLOAD_REQUEST_EMPTY"));
                if (String.IsNullOrWhiteSpace(request.CustomerPartyName)) return this.GetFailureResult(-1, L("COMMON_INCORRECT_PARAMETERS"));
                if (request.Containers == null || request.Containers.Count == 0) return this.GetFailureResult(-1, L("COMMON_INCORRECT_PARAMETERS"));
                var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
                // 收貨：Externalfunction/Subfunction 在此設妥(Web/General)，Action 由 BLL 流程(InboundSubProcessModule=Receiving / MoveSubProcessModule=Move)逐步設定。
                _instance.TracingAgent.BeginTracing("", request);
                _instance.TracingAgent.TransactionInfo.Externalfunction = TransactionlogExternalfunction.Web;
                _instance.TracingAgent.TransactionInfo.Subfunction = TransactionlogSubfunction.General;
                var result = _instance.ReceivingByTransload(request);
                _instance.TracingAgent.EndTracing(result);
                if (!result.Success) return this.GetFailureResult(-1, result.Message);
                var content = result.Content;
                var response = new TransloadReceivingResponseModel
                {
                    ManifestUID = content?.ManifestUID ?? Guid.Empty,
                    Vessels = new List<TransloadReceivingVesselResult>(),
                };
                if (content?.Vessels != null)
                {
                    foreach (var v in content.Vessels)
                    {
                        response.Vessels.Add(new TransloadReceivingVesselResult
                        {
                            VesselUID = v.UID,
                            ConNo = v.RefNo,
                            Status = v.Status,
                        });
                    }
                }
                return base.Json(base.GetSuccessResult(response));
            }
            catch (Exception ex)
            {
                return base.GetFailureResult(-1, ex.Message);
            }
        }

        /// <summary>
        /// 作廢進貨(Void)：ManifestUID 入口。BLL VoidInboundByTransload —— 旁路 RemoveWorkOrder 退收貨(扣 onhand + 刪 pod/payload
        /// + void ticket + 刪 workorder) → DeleteManifest 軟刪 manifest/BOL/Vessel；本地、不同步、不靠 HomeAddressRelation。
        /// 庫存已被後續出貨配置/出貨消耗者拒絕作廢。前端 inbound.js voidManifest 送 manifestUID。
        /// </summary>
        [HttpPost]
        [ActionName("VoidInbound")]
        public IHttpActionResult VoidInbound([FromUri] Guid manifestUID)
        {
            InitDIRoot();
            if (manifestUID == Guid.Empty) return this.GetFailureResult(-1, L("COMMON_INCORRECT_PARAMETERS"));
            using (var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager)
            {
                // 作廢進貨：Web/General 在此設妥，Action 由 BLL 退收貨流程設定。
                _instance.TracingAgent.BeginTracing("", manifestUID);
                _instance.TracingAgent.TransactionInfo.Externalfunction = TransactionlogExternalfunction.Web;
                _instance.TracingAgent.TransactionInfo.Subfunction = TransactionlogSubfunction.General;
                var rs = _instance.VoidInboundByTransload(manifestUID);
                _instance.TracingAgent.EndTracing(rs);
                if (!rs.Success) return this.GetFailureResult(-1, rs.Message);
                return this.Json(this.GetSuccessResult(new { ManifestUID = manifestUID, Voided = true }));
            }
        }

        /// <summary>
        /// 作廢出貨(Void)：ManifestUID 入口。BLL VoidOutboundByTransload —— DeleteManifest cascade(void ticket + 還 onhand
        /// + 軟刪 manifest/BOL/Vessel/工單鏈)；本地、不同步、不靠 HomeAddressRelation。前端 outbound.js voidOutbound 送 manifestUID。
        /// </summary>
        [HttpPost]
        [ActionName("VoidOutbound")]
        public IHttpActionResult VoidOutbound([FromUri] Guid manifestUID)
        {
            InitDIRoot();
            if (manifestUID == Guid.Empty) return this.GetFailureResult(-1, L("COMMON_INCORRECT_PARAMETERS"));
            using (var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager)
            {
                // 作廢出貨：Web/General 在此設妥，Action 由 BLL DeleteManifest cascade(OutboundRollbackProcesser=ReturnTicketToOpen / 還 onhand)設定。
                _instance.TracingAgent.BeginTracing("", manifestUID);
                _instance.TracingAgent.TransactionInfo.Externalfunction = TransactionlogExternalfunction.Web;
                _instance.TracingAgent.TransactionInfo.Subfunction = TransactionlogSubfunction.General;
                var rs = _instance.VoidOutboundByTransload(manifestUID);
                _instance.TracingAgent.EndTracing(rs);
                if (!rs.Success) return this.GetFailureResult(-1, rs.Message);
                return this.Json(this.GetSuccessResult(new { ManifestUID = manifestUID, Voided = true }));
            }
        }

        /// <summary>
        /// 建立出貨配置（auto-assign）。沿用既有 OrderManager.Allocated。前端只給 CustomerUID 時補 PartyName。
        /// 失敗訊息上拋(原本一律 IsComplete=true 會吞掉配貨失敗，前端誤判成功)。UI 規格：§6.7/§7.4.1。
        /// </summary>
        [HttpPost]
        [ActionName("Allocated")]
        public IHttpActionResult Allocated(AllocatedRequest request)
        {
            OverrideOperator(request?.CreatedBy);   // 用操作者帳號覆寫本請求 auth(須在 InitDIRoot 前)
            InitDIRoot();
            if (request == null || (string.IsNullOrEmpty(request.CustomerPartyName) && request.CustomerUID == Guid.Empty) || request.WarehouseUID == Guid.Empty)
                return this.BadRequest(L("COMMON_INCORRECT_PARAMETERS"));
            if (string.IsNullOrEmpty(request.CustomerPartyName) && request.CustomerUID != Guid.Empty)
            {
                // facade 放寬：前端只給 CustomerUID 時補 PartyName(下游 manager 實際以 CustomerUID 配貨)
                request.CustomerPartyName = YAEP.WMS.Cache.Redis.DrKnowAll.GetCustomer(request.CustomerUID)?.ID ?? "-";
            }
            // BOL/Vessel/VesselManifest/ManifestItem 及 PickAll 的 CreatedBy 都吃 request.RequestBy(非 auth 蓋章)；
            // 設成操作者帳號，使這些記錄與 auth 覆寫的其餘記錄一致(未給則維持原值)。
            if (!string.IsNullOrWhiteSpace(request.CreatedBy)) request.RequestBy = request.CreatedBy;
            // Transload 出貨一律走新 planner(TransloadAllocatePlanner)：指定 SourcePayloadUID→該 payload 扣；未指定→ArrivalDate FIFO。
            request.AllocateMode = AllocateType.TransloadAllocate;
            using (var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager)
            {
                _instance.TracingAgent.BeginTracing("", request);
                // 配貨：補 Web/General(原僅 BeginTracing)，Action 由 BLL 配貨流程設定。
                _instance.TracingAgent.TransactionInfo.Externalfunction = TransactionlogExternalfunction.Web;
                _instance.TracingAgent.TransactionInfo.Subfunction = TransactionlogSubfunction.General;
                var rs = _instance.Allocated(request);
                _instance.TracingAgent.EndTracing(rs);
                // 合併 CompleteOutbound：配貨全數成功(無缺貨)→直接完成揀貨(PickAll 至 manifest=500)，前端只需呼叫此一支。
                // 有缺貨(rs.Content.IsComplete=false)則保留為待處理單、不完成(行為同舊版前端)。
                if (rs.Success && rs.Content != null && rs.Content.IsComplete)
                {
                    // PickAll 的 CreatedBy 與 Allocated 一致(操作者帳號；未給退回 RequestBy)。
                    var by = !string.IsNullOrWhiteSpace(request.CreatedBy) ? request.CreatedBy : request.RequestBy;
                    CompleteOutboundCore(request.RefNo, by);
                }
                var _msg = rs.Message;
                if (!rs.Success && rs.InnerException != null)
                    _msg = (rs.Message ?? "") + " | EX: " + rs.InnerException.Message + " @@ " + rs.InnerException.StackTrace;
                return this.Json(this.GetSuccessResult<IAllocatedResponse>(rs.Content, _msg, rs.Success));
            }
        }

        /// <summary>
        /// 出貨完成(揀貨)：查該 outbound 單的 WorkOrder_Payload(DAL) → OrderManager.PickAll(重試到 manifest=500)。
        /// 完整出貨 = 先 Allocated 再 CompleteOutbound。DB 讀取(payload UID/狀態)在 DAL，PickAll 編排留 controller。
        /// </summary>
        [HttpPost]
        [ActionName("CompleteOutbound")]
        public IHttpActionResult CompleteOutbound([FromUri] string refNo)
        {
            InitDIRoot();
            if (string.IsNullOrEmpty(refNo)) return this.BadRequest(L("COMMON_INCORRECT_PARAMETERS"));
            int status = CompleteOutboundCore(refNo, null);
            if (status < 0) return this.GetFailureResult(-1, L("TRANSLOAD_NO_OUTBOUND_WORKORDER"));
            return this.Json(this.GetSuccessResult(new { RefNo = refNo, ManifestStatus = status, Completed = (status == 500) }));
        }

        /// <summary>
        /// 出貨完成核心(PickAll 重試到 manifest=500)，回最終 manifest 狀態(-1=查無出貨工作單)。
        /// createdBy：PickAll 產生的票/異動操作者帳號(需與 Allocated 的 CreatedBy 一致)；空→"transload"。
        /// 供 Allocated(合併自動完成) 與 CompleteOutbound(向後相容) 共用。PickAll 內以 RequestBy 寫 CreatedBy/ModifiedBy。
        /// </summary>
        private int CompleteOutboundCore(string refNo, string createdBy)
        {
            var reader = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
            var wpls = (reader.GetOutboundPickPayloadUIDs(refNo).Content ?? Enumerable.Empty<Guid>()).ToList();
            if (wpls.Count == 0) return -1;
            var by = string.IsNullOrWhiteSpace(createdBy) ? "transload" : createdBy;
            int status = reader.GetManifestStatusByRefNo(refNo, 2).Content;
            // PickAll 重試到 manifest=500（PickAll 內 BatchAddLog 需 TransactionInfo 三段設妥，比照 OrderController.PickAll）。
            for (int attempt = 0; attempt < 4 && status != 500; attempt++)
            {
                using (var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager)
                {
                    var req = new PickAllRequest { RefNo = refNo, RequestFunction = 2, ChangeStatus = 0, ItemRefUID = wpls, RequestBy = by };
                    try
                    {
                        _instance.TracingAgent.TransactionInfo.Externalfunction = TransactionlogExternalfunction.Web;
                        _instance.TracingAgent.TransactionInfo.Subfunction = TransactionlogSubfunction.General;
                        _instance.TracingAgent.TransactionInfo.Action = TransactionlogAction.PickAll;
                        _instance.TracingAgent.BeginTracing("", req);
                        var pr = _instance.PickAll(req);
                        _instance.TracingAgent.EndTracing(pr);
                    }
                    catch { /* 以 manifest 狀態為準 */ }
                }
                status = reader.GetManifestStatusByRefNo(refNo, 2).Content;
            }
            return status;
        }

        /// <summary>
        /// 收貨完成（Transload）：對指定 Manifest 觸發系統完成（IsAllPass，ActQty=EstQty）
        /// → 由 InboundSubProcessModule 建 WMS_PayLoad(Stock) + WMS_Inventory + 推進狀態。
        /// 對應 Receiving 的第二段；ManifestUID 由 Receiving 回應取得。
        /// </summary>
        /// <param name="request">{ ManifestUID }</param>
        [HttpPost]
        [ActionName("CompleteReceiving")]
        public IHttpActionResult CompleteReceiving([FromBody] TransloadCompleteReceivingRequestModel request)
        {
            try
            {
                InitDIRoot();
                if (request == null || request.ManifestUID == Guid.Empty)
                {
                    return base.GetFailureResult(-1, L("COMMON_INCORRECT_PARAMETERS"));
                }

                var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
                // 收貨完成：Web/General 在此設妥，Action 由 BLL ticket 流程設定。
                _instance.TracingAgent.BeginTracing("", request);
                _instance.TracingAgent.TransactionInfo.Externalfunction = TransactionlogExternalfunction.Web;
                _instance.TracingAgent.TransactionInfo.Subfunction = TransactionlogSubfunction.General;
                var result = _instance.CompleteReceivingByTransload(request.ManifestUID);
                _instance.TracingAgent.EndTracing(result);
                if (!result.Success)
                {
                    return base.GetFailureResult(-1, result.Message);
                }
                return base.Json(base.GetSuccessResult(new { ManifestUID = request.ManifestUID, IsComplete = true }));
            }
            catch (Exception ex)
            {
                return base.GetFailureResult(-1, ex.Message);
            }
        }

        /// <summary>
        /// 庫存查詢（在庫）。分支契約：InventorySearchParameters { CustomerUID, WarehouseUID }（status/keyword 前端過濾）。
        /// 沿用既有 InventoryManager.GetInventory + PackageManager(UOM 換算) + DrKnowAll；櫃屬性(Loading/Stackable/Weight/Volume)
        /// 與到倉日/櫃號以「最早到倉的代表櫃」為準(D2)。[主線移轉 2026-06-04] 採分支版；#4 櫃屬性 raw SQL 已抽至
        /// DAL(TransloadReadRepository.GetInventoryVesselAttrs)，其餘 Manager 編排留 controller。原主線版(CustomerPartyName/Key +
        /// GetTransloadInventoryList)移至檔尾 #region Legacy code。⚠️實務必帶 CustomerUID 或 WarehouseUID 過濾（全量約 57k 筆）。
        /// </summary>
        [HttpPost]
        [ActionName("GetInventory")]
        public IHttpActionResult GetInventory(InventorySearchParameters parameters)
        {
            InitDIRoot();
            parameters = parameters ?? new InventorySearchParameters();
            // 相容單值(舊版 CustomerUID/WarehouseUID)與多選 array(新版 CustomerUIDs/WarehouseUIDs)：兩者合併，由 helper 解析。
            var custIn = new List<Guid>();
            if (parameters.CustomerUIDs != null) custIn.AddRange(parameters.CustomerUIDs);
            if (parameters.CustomerUID.HasValue) custIn.Add(parameters.CustomerUID.Value);
            var whIn = new List<Guid>();
            if (parameters.WarehouseUIDs != null) whIn.AddRange(parameters.WarehouseUIDs);
            if (parameters.WarehouseUID.HasValue) whIn.Add(parameters.WarehouseUID.Value);
            if (!TryResolveTransloadFilter(custIn, whIn, out var resolvedCust, out var whList, out var filterError)) return filterError;
            var custSet = new HashSet<Guid>(resolvedCust);

            // 用 token 群組(公司別)把 item 範圍縮小推進 DB：取「使用者群組內、且屬選定客戶」的料號(產品掛公司層 GroupUID)。
            var userGroups = new HashSet<Guid>(this.getGroupsByUser() ?? Enumerable.Empty<Guid>());
            var products = YAEP.WMS.Cache.Redis.DrKnowAll.GetProduct();
            var customers = YAEP.WMS.Cache.Redis.DrKnowAll.GetCustomer();

            // 推進 DB(SQL 端 ItemUID IN @PHierarchy)，避免整張 WMS_Inventory 全表 GROUP BY 掃描。
            // 料號可能 >2100 → 分批呼叫再合併(避 2100 參數上限)。
            var customerItemUIDs = products
                .Where(p => p != null && userGroups.Contains(p.GroupUID) && custSet.Contains(p.CustomerUID))
                .Select(p => p.UID).Distinct().ToList();
            if (customerItemUIDs.Count == 0)
            {
                return base.GetDataNotFoundResult();
            }
            const int INV_ITEM_BATCH = 1900;
            // [2026-06-10] 在庫數量改以 WMS_PayLoad 為準：OnHand=Type=1(Stock)/Status=500、Allocated=Type=2/Status=500，
            // 不再讀 WMS_Inventory 帳冊(帳冊與 PayLoad 可能因收貨/出貨包裝單位不同而分岔；Transload 全鏈以 PayLoad 為事實來源)。
            var orderManager = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
            var onhandRows = new List<ITransloadPayloadOnhandRow>();
            for (int off = 0; off < customerItemUIDs.Count; off += INV_ITEM_BATCH)
            {
                var chunk = customerItemUIDs.Skip(off).Take(INV_ITEM_BATCH).ToArray();
                var batch = orderManager.GetTransloadPayloadOnhand(chunk, whList);
                if (batch != null && batch.Success && batch.Content != null) onhandRows.AddRange(batch.Content);
            }
            if (onhandRows.Count == 0)
            {
                return base.GetDataNotFoundResult();
            }

            // 補產品(SKU/名/客戶)與客戶名(DrKnowAll)；OnHandQty/AllocatedQty 為原生包裝單位數，件數換算在投影段用包裝樹做。
            var resultObject = onhandRows.Join(products, i => i.ItemUID, p => p.UID, (i, p) => new
            {
                i.WarehouseUID,
                i.PackageUID,
                i.ItemUID,
                i.OnHandQty,
                i.AllocatedQty,
                ItemName = p.Name,
                SKU = p.ID,
                p.CustomerUID,
            })
            .Where(i => custSet.Contains(i.CustomerUID))
            .Join(customers, i => i.CustomerUID, c => c.UID, (i, c) => new
            {
                i.WarehouseUID,
                i.PackageUID,
                WarehouseName = YAEP.WMS.Cache.Redis.DrKnowAll.GetWarehouse(i.WarehouseUID)?.Name,
                i.ItemUID,
                i.OnHandQty,
                i.AllocatedQty,
                i.ItemName,
                i.SKU,
                i.CustomerUID,
                CustomerID = c.ID,
                CustomerName = c.Name,
                Type = (int)InventoryType.Stock,
            })
            .ToList();

            var packageManager = FactoryUtils.GetPackageFactory(this.GetAuthenticationInfo()).CreatePackageManager();
            var packageUIDs = resultObject.GroupBy(o => o.PackageUID).Select(g => g.Key).ToArray();
            var treeList = packageManager.GetPackageTrees(packageUIDs);
            // 包裝樹索引：PackageUID → 樹索引(惰性填)，避免每列對所有樹做 Find 掃描(原 O(列×樹))。
            var treeContent = treeList?.Content?.ToList();
            var treeIdxByPkg = new Dictionary<Guid, int>();

            // [主線移轉 2026-06-04] 櫃屬性(Loading/Stackable/Weight/Volume)+到倉日+櫃號：raw SQL 已移至
            // DAL(GetInventoryVesselAttrs)；此處只依 item+倉 聚合「最早到倉的代表櫃」(null 到倉日排最後,真值優先)。
            var arrivalByItemWh = new Dictionary<string, DateTime>();        // 最早到倉日 → ArrivalDateActual 顯示(不含結算)
            var arrivalMaxByItemWh = new Dictionary<string, DateTime>();     // 最晚到倉日(顯示備用)
            var agingStartByItemWh = new Dictionary<string, DateTime>();     // 最早 aging 起算日(COALESCE 含結算) → 最長 aging
            var agingStartMaxByItemWh = new Dictionary<string, DateTime>();  // 最晚 aging 起算日(COALESCE 含結算) → 最短 aging
            var conNosByItemWh = new Dictionary<string, SortedSet<string>>();
            var ltByKey = new Dictionary<string, int?>();
            var stByKey = new Dictionary<string, int?>();
            var wtByKey = new Dictionary<string, decimal?>();
            var volByKey = new Dictionary<string, decimal?>();
            var repArrByKey = new Dictionary<string, DateTime>();
            {
                var orderMgr = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
                // 只取本客戶料號的櫃屬性(原本無過濾→每次撈全庫 ~1.6 萬筆 Type=1/Status=500 payload)；>1900 分批合併。
                var attrList = new List<ITransloadInventoryVesselAttrRow>();
                for (int aoff = 0; aoff < customerItemUIDs.Count; aoff += INV_ITEM_BATCH)
                {
                    var achunk = customerItemUIDs.Skip(aoff).Take(INV_ITEM_BATCH).ToArray();
                    var ar = orderMgr.GetInventoryVesselAttrs(achunk);
                    if (ar != null && ar.Success && ar.Content != null) attrList.AddRange(ar.Content);
                }
                var attrRows = (IEnumerable<ITransloadInventoryVesselAttrRow>)attrList;
                foreach (var row in attrRows)
                {
                    if (!row.WarehouseUID.HasValue) continue;
                    var key = row.ItemUID.ToString() + "|" + row.WarehouseUID.Value.ToString() + "|" + row.PackageUID.ToString();
                    DateTime? dt = row.Arr;
                    if (dt.HasValue)
                    {
                        if (!arrivalByItemWh.TryGetValue(key, out var cur) || dt.Value < cur) arrivalByItemWh[key] = dt.Value;
                        if (!arrivalMaxByItemWh.TryGetValue(key, out var curMax) || dt.Value > curMax) arrivalMaxByItemWh[key] = dt.Value;
                    }
                    // aging 起算日(含結算)：最早→最長 aging、最晚→最短 aging。有結算日從最晚結算日起算(否則 ArrivalDate→ReceivedDate)。
                    DateTime? ags = row.AgingStart;
                    if (ags.HasValue)
                    {
                        if (!agingStartByItemWh.TryGetValue(key, out var curA) || ags.Value < curA) agingStartByItemWh[key] = ags.Value;
                        if (!agingStartMaxByItemWh.TryGetValue(key, out var curAMax) || ags.Value > curAMax) agingStartMaxByItemWh[key] = ags.Value;
                    }
                    if (!string.IsNullOrWhiteSpace(row.RefNo))
                    {
                        if (!conNosByItemWh.TryGetValue(key, out var set)) { set = new SortedSet<string>(); conNosByItemWh[key] = set; }
                        set.Add(row.RefNo);
                    }
                    var arrRep = dt ?? DateTime.MaxValue;
                    if (!repArrByKey.TryGetValue(key, out var curRep) || arrRep < curRep)
                    {
                        repArrByKey[key] = arrRep;
                        ltByKey[key] = row.LoadingType;
                        stByKey[key] = row.StackableType;
                        wtByKey[key] = row.Weight;
                        volByKey[key] = row.Volume;
                    }
                }
            }

            // StorageStatus：per (item,倉,包裝)——每櫃狀態歸到其在庫包裝再彙總，與 detail per-container 一致；key="itemUID|warehouseUID|packageUID"(小寫)。
            var statusByItemWh = new Dictionary<string, string>();
            {
                var statusRs = orderManager.GetTransloadStorageStatusByPackage(customerItemUIDs.ToArray(), whList);
                if (statusRs != null && statusRs.Success && statusRs.Content != null) statusByItemWh = statusRs.Content;
            }

            var r = resultObject.Select(i =>
            {
                int ti;
                if (!treeIdxByPkg.TryGetValue(i.PackageUID, out ti))
                {
                    ti = treeContent == null ? -1 : treeContent.FindIndex(t => t.Find(i.PackageUID) != null);
                    treeIdxByPkg[i.PackageUID] = ti;
                }
                var tree = ti >= 0 ? treeContent[ti] : null;
                var package = tree?.Find(i.PackageUID);
                string packageName = package?.Name;
                string packageTree = tree?.GetTreeString(n => YAEP.WMS.Cache.Redis.DrKnowAll.GetPackageUom(n.UOM)?.Name);
                string uomName = YAEP.WMS.Cache.Redis.DrKnowAll.GetPackageUom(package?.UOM ?? Guid.Empty)?.Name;
                // OnHand 顯示數 = 原生包裝單位數(i.OnHandQty)；OnHandPcs / Allocated 用包裝樹換算到最小單位件數。
                int onHandUom = i.OnHandQty;
                int onHandPcs = i.OnHandQty;
                int allocateReceiveQty = i.AllocatedQty;
                if (package != null && tree != null)
                {
                    var minNode = tree.GetMinNode();
                    try
                    {
                        var pcsConv = packageManager.GetReceivePackageUomQuantity(tree, package.UID, minNode.UID, i.OnHandQty);
                        if (pcsConv.Success) { onHandPcs = pcsConv.Content; }
                    }
                    catch { /* 保底用原生數 */ }
                    if (i.AllocatedQty > 0)
                    {
                        try
                        {
                            var allocConv = packageManager.GetReceivePackageUomQuantity(tree, package.UID, minNode.UID, i.AllocatedQty);
                            if (allocConv.Success) { allocateReceiveQty = allocConv.Content; }
                        }
                        catch { /* 保底用原生數 */ }
                    }
                }
                // StorageStatus 由 BLL(原收量 vs 在庫件數比)決定；查無則保底 IN_STORAGE。
                string storageStatus = statusByItemWh.TryGetValue(
                    i.ItemUID.ToString().ToLower() + "|" + i.WarehouseUID.ToString().ToLower() + "|" + i.PackageUID.ToString().ToLower(), out var _storageSt) ? _storageSt : "IN_STORAGE";
                string itemWhKey = i.ItemUID.ToString() + "|" + i.WarehouseUID.ToString() + "|" + i.PackageUID.ToString();
                DateTime? arrival = arrivalByItemWh.TryGetValue(itemWhKey, out var _arrDt) ? _arrDt : (DateTime?)null;          // 最早(ArrivalDateActual 顯示)
                DateTime? agingStart = agingStartByItemWh.TryGetValue(itemWhKey, out var _agsDt) ? _agsDt : (DateTime?)null;        // 最早 aging 起算(含結算→最長 aging)
                DateTime? agingStartMax = agingStartMaxByItemWh.TryGetValue(itemWhKey, out var _agsMaxDt) ? _agsMaxDt : (DateTime?)null; // 最晚 aging 起算(含結算→最短 aging)
                string conNos = conNosByItemWh.TryGetValue(itemWhKey, out var _cset) && _cset.Count > 0 ? string.Join(", ", _cset) : null;

                // === 欄位名稱對齊「Inventory 頁(權威結構)」===
                return new
                {
                    id = Guid.NewGuid().ToString(),         // DataTable 列 key
                    UID = i.PackageUID,
                    i.PackageUID,
                    i.WarehouseUID,
                    i.WarehouseName,
                    i.ItemUID,
                    SKU = i.SKU,
                    i.ItemName,
                    i.CustomerUID,
                    i.CustomerID,
                    i.CustomerName,
                    PackageName = packageName,
                    PackageTree = packageTree,
                    UOM = uomName,
                    OnHand = onHandUom,                     // 收貨 UOM 單位數
                    OnHandPcs = onHandPcs,                  // 件數(Each) 真值
                    AllocatedQty = allocateReceiveQty,
                    AvailableQty = onHandPcs,
                    TypeName = YAEP.Utilities.EnumerableData.GetName<InventoryType>(i.Type),
                    StorageStatus = storageStatus,
                    ConNo = conNos,                         // 該列(料+倉+包裝)所在櫃號(Vessel.RefNo,多櫃逗號分隔)
                    LoadingType = (ltByKey.TryGetValue(itemWhKey, out var _lt) ? _lt : (int?)null),
                    StackableType = (stByKey.TryGetValue(itemWhKey, out var _st) ? _st : (int?)null),
                    Weight = (wtByKey.TryGetValue(itemWhKey, out var _wt) ? _wt : (decimal?)null),
                    Volume = (volByKey.TryGetValue(itemWhKey, out var _vol) ? _vol : (decimal?)null),
                    ArrivalDateActual = arrival?.ToString("yyyy-MM-dd"),
                    // 起算日改 ArrivalDate 優先後可能是未來日 → 負數 clamp 0。
                    AgingDays = agingStart.HasValue ? (int?)Math.Max(0, (DateTime.Now.Date - agingStart.Value.Date).Days) : (int?)null,         // 最長(向後相容；=最早 aging 起算)
                    AgingDaysMax = agingStart.HasValue ? (int?)Math.Max(0, (DateTime.Now.Date - agingStart.Value.Date).Days) : (int?)null,      // 最長 aging(最早 aging 起算，含結算)
                    AgingDaysMin = agingStartMax.HasValue ? (int?)Math.Max(0, (DateTime.Now.Date - agingStartMax.Value.Date).Days) : (int?)null, // 最短 aging(最晚 aging 起算，含結算)
                    FreeDays = (int?)null,                  // TODO: T2 S_Contract_Demurrage/S_Client.Free_Days
                    Cartons = (int?)null,
                    Pallets = (int?)null,
                };
            });

            // 只枚舉一次：原本 r.Count() 與 GetSuccessResult(r) 會把 lazy Select 重算兩遍。
            var list = r.ToList();
            if (list.Count > 0)
            {
                var actionResult = this.GetSuccessResult(list);
                return this.Json(actionResult);
            }
            else
            {
                return base.GetDataNotFoundResult();
            }
        }

        /// <summary>裝卸型碼 → 顯示名稱（10=F2F/20=F2P/30=P2P/40=Full Container）；無對應碼回 null。</summary>
        private static string loadingTypeName(int? code)
        {
            switch (code)
            {
                case 10: return "F2F";
                case 20: return "F2P";
                case 30: return "P2P";
                case 40: return "Full Container";
                default: return null;
            }
        }

        /// <summary>可堆疊碼 → 顯示名稱（0=Stackable/1=Non-Stackable）；無對應碼回 null。</summary>
        private static string stackableTypeName(int? code)
        {
            switch (code)
            {
                case 0: return "Stackable";
                case 1: return "Non-Stackable";
                default: return null;
            }
        }

        /// <summary>
        /// 解析某 manifest 的包裝單位(UOM)顯示名稱：取該 manifest 所有 PackageUID 的 UomName（DrKnowAll 快取），
        /// 去重後以「/」串接。無資料回 null；同 manifest 出現多種單位時回如「Pallet/Box」。
        /// </summary>
        private string resolvePackageUom(IEnumerable<ITransloadInboundPackageViewModel> packages, Guid manifestUID)
        {
            var names = packages
                .Where(p => p.ManifestUID == manifestUID)
                .Select(p => YAEP.WMS.Cache.Redis.DrKnowAll.GetPackage(p.PackageUID)?.UomName)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct()
                .ToList();
            return names.Count == 0 ? null : string.Join("/", names);
        }

        /// <summary>
        /// 建立預設三層巢狀包裝 PALLET → BOX → EACH（Quantity=1、尺寸 0）。任一步失敗回 false。
        /// </summary>
        private bool createDefaultPackages(Guid itemUID, Guid versionUID)
        {
            var packageManager = FactoryUtils.GetPackageFactory(this.GetAuthenticationInfo()).CreatePackageManager();
            var levels = new[] { "PALLET", "BOX", "EACH" };
            Guid? parentUID = null;   // root(PALLET) 的 ParentUID 須為 null（非 Guid.Empty）
            foreach (var uom in levels)
            {
                var uomUID = this.handlePackageUOM(uom);
                if (uomUID == Guid.Empty)
                {
                    return false;
                }
                // 最外層(root，即 Pallet 層)長寬高固定 100；內層維持 0（供計費以固定棧板尺寸估體積）。
                // dim 即公分值 → 寫入 *CM 欄；Length/Width/Height(英吋)由 cm/2.54 換算(小數第3位)。
                int dim = parentUID == null ? 100 : 0;
                var package = new PackageModel
                {
                    UID = Guid.NewGuid(),
                    ParentUID = parentUID,
                    VersionUID = versionUID,
                    ItemUID = itemUID,
                    UOM = uomUID,
                    ID = uom,
                    Name = uom,
                    LengthCM = dim,
                    WidthCM = dim,
                    HeightCM = dim,
                    Length = CmToInch(dim),
                    Width = CmToInch(dim),
                    Height = CmToInch(dim),
                    GrossWeight = 0,
                    Quantity = 1,
                    Status = (int)PackageStatus.Active,
                    Type = 1,
                };
                var addResult = packageManager.AddPackage(package);
                if (!addResult.Success)
                {
                    return false;
                }
                parentUID = package.UID;
            }
            return true;
        }

        /// <summary>
        /// 依自訂結構（packages，外→內）建立巢狀包裝：每層 UOM 用傳入 UID（須存在於 UOM 主檔），
        /// Quantity=每父含幾個本層；依序串 ParentUID（第一筆 root=null）。任一步失敗（UOM 不存在 / AddPackage 失敗）回 false。
        /// </summary>
        private bool createCustomPackages(Guid itemUID, Guid versionUID, List<TransloadPackageLevelModel> packages)
        {
            var packageManager = FactoryUtils.GetPackageFactory(this.GetAuthenticationInfo()).CreatePackageManager();
            // 防呆：同一 UOM 不可重複出現在不同層。否則 DB 出現多筆同 UOM 包裝，
            // 收貨依 UOM 反查 PackageUID 會抓到不確定的那筆、回傳投影也會被 GroupBy(UOM) 吃掉 → 結構錯亂。
            var uomList = packages.Where(p => p != null).Select(p => p.UOM).ToList();
            if (uomList.Any(u => u == Guid.Empty) || uomList.Distinct().Count() != uomList.Count)
            {
                return false;
            }
            Guid? parentUID = null;   // root 的 ParentUID 須為 null
            for (int i = 0; i < packages.Count; i++)
            {
                var level = packages[i];
                if (level == null || level.UOM == Guid.Empty)
                {
                    return false;
                }
                var uomModel = YAEP.WMS.Cache.Redis.DrKnowAll.GetPackageUom(level.UOM);
                if (uomModel == null)
                {
                    return false;   // UOM 必須存在（前端由 GetUomList 選）
                }
                // 最外層(root=i0，即 Pallet 層)長寬高固定 100；內層維持 0（供計費以固定棧板尺寸估體積）。
                // dim 即公分值 → 寫入 *CM 欄；Length/Width/Height(英吋)由 cm/2.54 換算(小數第3位)。
                int dim = i == 0 ? 100 : 0;
                var package = new PackageModel
                {
                    UID = Guid.NewGuid(),
                    ParentUID = parentUID,
                    VersionUID = versionUID,
                    ItemUID = itemUID,
                    UOM = level.UOM,
                    ID = uomModel.ID,
                    Name = uomModel.Name,
                    LengthCM = dim,
                    WidthCM = dim,
                    HeightCM = dim,
                    Length = CmToInch(dim),
                    Width = CmToInch(dim),
                    Height = CmToInch(dim),
                    GrossWeight = 0,
                    // 最外層(root)固定 1；內層為「每個父層含幾個本層」，須為正整數，否則視為 1。
                    Quantity = i == 0 ? 1 : (level.Quantity > 0 ? level.Quantity : 1),
                    Status = (int)PackageStatus.Active,
                    Type = 1,
                };
                var addResult = packageManager.AddPackage(package);
                if (!addResult.Success)
                {
                    return false;
                }
                parentUID = package.UID;
            }
            return true;
        }

        /// <summary>
        /// 取得 UOM 的 UID；不存在則建立（find-or-create）。比照 ProductController.handlePackageUOM。
        /// </summary>
        private Guid handlePackageUOM(string uom)
        {
            bool uomExists = YAEP.WMS.Cache.Redis.DrKnowAll.GetPackageUom()?.Any(o => o.ID.Equals(uom, StringComparison.OrdinalIgnoreCase)) ?? false;
            if (!uomExists)
            {
                var uomManager = FactoryUtils.GetPackageFactory(this.GetAuthenticationInfo()).CreatePackageUomManager();
                var createUomResult = uomManager.CreateUom(uom, uom);
                if (createUomResult.Success)
                {
                    YAEP.WMS.Cache.Redis.DrKnowAll.RefreshPackageUom(createUomResult.Content);
                }
            }
            var model = YAEP.WMS.Cache.Redis.DrKnowAll.GetPackageUom()?.FirstOrDefault(o => o.ID.Equals(uom, StringComparison.OrdinalIgnoreCase));
            return model?.UID ?? Guid.Empty;
        }

        /// <summary>
        /// 公分 → 英吋換算（cm / 2.54），四捨五入到小數第 3 位。
        /// Package 層 Length/Width/Height 的單位慣例為英吋；*CM 欄位才存公分。
        /// </summary>
        private static decimal CmToInch(decimal cm)
            => Math.Round(cm / 2.54m, 3, MidpointRounding.AwayFromZero);

        #region Legacy code（主線移轉前的原始版本，已停用，保留供對照）

        // === 原主線 GetProducts（CustomerPartyName + ID 前綴比對 + ProductNameResponseModel）；2026-06-04 改用分支版 ===
        /*
        [HttpGet]
        [ActionName("GetProducts")]
        public IHttpActionResult GetProducts([FromUri] string keyword, [FromUri] string customerPartyName = null)
        {
            try
            {
                if (String.IsNullOrWhiteSpace(keyword))
                {
                    return base.GetFailureResult(-1, "Incorrect parameters: keyword");
                }
                keyword = keyword.Trim();
                if (keyword.Length < 3)
                {
                    return base.GetFailureResult(-1, "The keyword length must larger than 3.");
                }
                Guid? customerUID = null;
                if (!String.IsNullOrWhiteSpace(customerPartyName))
                {
                    var groupUIDs = this.getGroupsByUser() ?? Enumerable.Empty<Guid>();
                    var customer = groupUIDs
                        .Select(g => this.getCustomer(g, customerPartyName))
                        .FirstOrDefault(p => p != null);
                    if (customer == null)
                    {
                        return base.GetFailureResult(-1, L("MANIFEST_ORDER_ALLOCATED_NOT_FIND_CUSTOMERUID"));
                    }
                    customerUID = customer.UID;
                }
                var products = DrKnowAll.GetProduct().Where(o =>
                    !String.IsNullOrEmpty(o.ID)
                    && o.ID.StartsWith(keyword, StringComparison.OrdinalIgnoreCase)
                    && (!customerUID.HasValue || o.CustomerUID == customerUID.Value)).ToList();
                var itemUIDs = products.Select(o => o.UID).ToArray();
                var packages = DrKnowAll.GetPackage().Where(p => itemUIDs.Contains(p.ItemUID)).ToList();
                var list = products.Select(o =>
                {
                    var model = new ProductNameResponseModel
                    {
                        ItemID = o.ID, ItemName = o.Name, ItemUID = o.UID,
                        CustomerUID = o.CustomerUID, CustomerName = o.CustomerName,
                    };
                    foreach (var p in packages.Where(p => p.ItemUID == o.UID).OrderByDescending(x => x.CreatedOn))
                    {
                        model.Package.Add(new ProductNamePackageResponseModel
                        {
                            VersionID = p.VersionId, ItemName = o.ID, PackageName = p.Name,
                            PackageUID = p.UID, ItemUID = p.ItemUID,
                        });
                    }
                    return model;
                }).OrderBy(o => o.ItemID).ToList();
                return base.Json(base.GetSuccessResult(list));
            }
            catch (Exception ex)
            {
                return base.GetFailureResult(-1, ex.Message);
            }
        }
        */

        // === 原主線 GetManifestList（CustomerPartyName + BLL GetTransloadInboundList + TransloadManifestListResponseModel）；2026-06-04 改用分支契約 ===
        /*
        [HttpPost]
        [ActionName("GetManifestList")]
        public IHttpActionResult GetManifestList([FromBody] TransloadGetManifestListRequestModel request)
        {
            try
            {
                InitDIRoot();
                request = request ?? new TransloadGetManifestListRequestModel();
                Guid? customerUID = null;
                if (!String.IsNullOrWhiteSpace(request.CustomerPartyName))
                {
                    var groupUIDs = this.getGroupsByUser() ?? Enumerable.Empty<Guid>();
                    var customer = groupUIDs
                        .Select(g => this.getCustomer(g, request.CustomerPartyName.Trim()))
                        .FirstOrDefault(p => p != null);
                    if (customer == null)
                    {
                        return base.GetFailureResult(-1, L("MANIFEST_ORDER_ALLOCATED_NOT_FIND_CUSTOMERUID"));
                    }
                    customerUID = customer.UID;
                }
                var key = String.IsNullOrWhiteSpace(request.Key) ? null : request.Key.Trim();
                var manifestManager = this.DIContainer.ManifestFactory.CreateManger().ManifestManager;
                var result = manifestManager.GetTransloadInboundList(customerUID, request.Status, key);
                if (!result.Success)
                {
                    return base.GetFailureResult(-1, result.Message);
                }
                var rows = result.Content?.Rows;
                if (rows == null)
                {
                    return base.Json(base.GetSuccessResult(new List<TransloadManifestListResponseModel>()));
                }
                var onhandPackages = result.Content?.OnhandPackages ?? Enumerable.Empty<ITransloadInboundPackageViewModel>();
                var receivedPackages = result.Content?.ReceivedPackages ?? Enumerable.Empty<ITransloadInboundPackageViewModel>();
                var today = DateTime.Today;
                var enriched = rows.Select(m =>
                {
                    var customer = DrKnowAll.GetCustomer(m.PartyUID);
                    var warehouse = DrKnowAll.GetWarehouse(m.WarehouseUID);
                    return new TransloadManifestListResponseModel
                    {
                        ManifestUID = m.UID, ManifestName = m.ManifestName, CustomerUID = m.PartyUID,
                        CustomerID = customer?.ID, CustomerName = customer?.Name,
                        WarehouseUID = m.WarehouseUID, WarehouseName = warehouse?.Name,
                        Description = m.Description, Status = (int)m.Status, StatusName = m.Status.ToString(),
                        CreatedOn = m.CreatedOn, ContainerCount = m.ContainerCount,
                        ArrivalDate = m.ArrivalDate,
                        AgingDays = m.ArrivalDate.HasValue ? (int?)(today - m.ArrivalDate.Value.Date).Days : null,
                        Qty = m.OnhandQty, UOM = resolvePackageUom(onhandPackages, m.UID),
                        ReceivedQty = m.ReceivedQty, ReceivedUOM = resolvePackageUom(receivedPackages, m.UID),
                    };
                }).ToList();
                return base.Json(base.GetSuccessResult(enriched));
            }
            catch (Exception ex)
            {
                return base.GetFailureResult(-1, ex.Message);
            }
        }
        */

        // === 原主線 Receiving（= 現役 ReceivingByTransload 同邏輯，僅 action 名不同）；2026-06-04 改名為 ReceivingByTransload ===
        /*
        [HttpPost]
        [ActionName("Receiving")]
        public IHttpActionResult Receiving([FromBody] TransloadReceivingRequestModel request)
        {
            try
            {
                InitDIRoot();
                if (request == null)
                {
                    return base.GetFailureResult(-1, L("TRANSLOAD_REQUEST_EMPTY"));
                }
                if (String.IsNullOrWhiteSpace(request.CustomerPartyName))
                {
                    return base.GetFailureResult(-1, L("COMMON_INCORRECT_PARAMETERS"));
                }
                if (request.Containers == null || request.Containers.Count == 0)
                {
                    return base.GetFailureResult(-1, L("COMMON_INCORRECT_PARAMETERS"));
                }
                var _instance = this.DIContainer.ManifestFactory.CreateManger().OrderManager;
                var result = _instance.ReceivingByTransload(request);
                if (!result.Success)
                {
                    return base.GetFailureResult(-1, result.Message);
                }
                var content = result.Content;
                var response = new TransloadReceivingResponseModel
                {
                    ManifestUID = content?.ManifestUID ?? Guid.Empty,
                    Vessels = new List<TransloadReceivingVesselResult>(),
                };
                if (content?.Vessels != null)
                {
                    foreach (var v in content.Vessels)
                    {
                        response.Vessels.Add(new TransloadReceivingVesselResult
                        {
                            VesselUID = v.UID, ConNo = v.RefNo, Status = v.Status,
                        });
                    }
                }
                return base.Json(base.GetSuccessResult(response));
            }
            catch (Exception ex)
            {
                return base.GetFailureResult(-1, ex.Message);
            }
        }
        */

        // === 原主線 GetInventory（CustomerPartyName/Key + BLL GetTransloadInventoryList + TransloadInventoryResponseModel）；2026-06-04 改用分支契約(CustomerUID/WarehouseUID) ===
        // 註：此版分層較乾淨(per-payload SQL 在 BLL)，但契約與前端不符；保留供日後可讀性/重構評估。輔助方法 loadingTypeName/stackableTypeName 仍在類別內。
        /*
        [HttpPost]
        [ActionName("GetInventory")]
        public IHttpActionResult GetInventory([FromBody] TransloadGetInventoryRequestModel request)
        {
            try
            {
                InitDIRoot();
                request = request ?? new TransloadGetInventoryRequestModel();
                Guid? customerUID = null;
                if (!String.IsNullOrWhiteSpace(request.CustomerPartyName))
                {
                    var groupUIDs = this.getGroupsByUser() ?? Enumerable.Empty<Guid>();
                    var customer = groupUIDs
                        .Select(g => this.getCustomer(g, request.CustomerPartyName.Trim()))
                        .FirstOrDefault(p => p != null);
                    if (customer == null)
                    {
                        return base.GetFailureResult(-1, L("MANIFEST_ORDER_ALLOCATED_NOT_FIND_CUSTOMERUID"));
                    }
                    customerUID = customer.UID;
                }
                var key = String.IsNullOrWhiteSpace(request.Key) ? null : request.Key.Trim();
                var manifestManager = this.DIContainer.ManifestFactory.CreateManger().ManifestManager;
                var result = manifestManager.GetTransloadInventoryList(customerUID, key);
                if (!result.Success)
                {
                    return base.GetFailureResult(-1, result.Message);
                }
                var rows = result.Content;
                if (rows == null)
                {
                    return base.Json(base.GetSuccessResult(new List<TransloadInventoryResponseModel>()));
                }
                var today = DateTime.Today;
                var enriched = rows.Select(r =>
                {
                    var customer = DrKnowAll.GetCustomer(r.PartyUID);
                    var warehouse = DrKnowAll.GetWarehouse(r.WarehouseUID);
                    var pkg = DrKnowAll.GetPackage(r.PackageUID);
                    return new TransloadInventoryResponseModel
                    {
                        PayLoadUID = r.PayLoadUID, ItemUID = r.ItemUID, SKU = r.SKU, ItemName = r.ItemName,
                        CustomerUID = r.PartyUID, CustomerName = customer?.Name,
                        WarehouseUID = r.WarehouseUID, WarehouseName = warehouse?.Name,
                        Qty = r.Qty, UOM = pkg?.UomName, OnHandPcs = r.OnHandPcs,
                        ConNo = r.ConNo, SealNo = r.SealNo, ContainerSize = r.ContainerSize,
                        LoadingType = r.LoadingType, LoadingTypeName = loadingTypeName(r.LoadingType),
                        StackableType = r.StackableType, StackableTypeName = stackableTypeName(r.StackableType),
                        ManifestUID = r.ManifestUID, ArrivalDate = r.ArrivalDate,
                        AgingDays = r.ArrivalDate.HasValue ? (int?)(today - r.ArrivalDate.Value.Date).Days : null,
                    };
                }).ToList();
                return base.Json(base.GetSuccessResult(enriched));
            }
            catch (Exception ex)
            {
                return base.GetFailureResult(-1, ex.Message);
            }
        }
        */

        #endregion
    }
}
