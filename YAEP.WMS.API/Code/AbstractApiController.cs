using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Http;
using YAEP.Interfaces;
using YAEP.WMS.Api.Models;
using YAEP.WMS.Controllers.Api;
using YAEP.WMS.DI.Agent;
using Unity;
using Unity.Injection;
using Unity.Resolution;
using System.Net;
using System.Net.Http;
using YAEP.Package.Interfaces;
using Microsoft.Security.Application;
using YAEP.WMS.API.Code;
using YAEP.WMS.Language.Resources;
using YAEP.Identities.DI;
using System.Web.Http.Results;
using System.Web.Mvc;
using System.Text;
using System.Runtime.Caching;
using YAEP.Identities.Interfaces;
using YAEP.Identities.Constants;
using YAEP.Core.Party.Interfaces;
using YAEP.Core.Party.DI;

namespace YAEP.WMS.Api.Code
{
    /// <summary>
    /// 
    /// </summary>
    public abstract class AbstractApiController : ApiController
    {
        private string CACHE_KEY = "DI_CONTAINER";
        protected readonly Lazy<IdentityFactory> _IdentityFactory;
        protected readonly Lazy<PartyFactory> _PartyFactory;
        /// <summary>
        /// 
        /// </summary>
        public AbstractApiController()
        {
            this._IdentityFactory = new Lazy<IdentityFactory>(() => FactoryUtils.GetIdentityFactory(GetAuthenticationInfo()));
            this._PartyFactory = new Lazy<PartyFactory>(() => FactoryUtils.GetPartyFactory(GetAuthenticationInfo()));

        }
        public IGroupManager GroupManager { get; set; }
        public IPartyManager PartyManager { get; set; }
        protected void InitDIRoot()
        {

            var authInfo = GetAuthenticationInfo();
            var factory = this.GetIdentityFactory();
            var partyfactory = this.GetPartyFactory();
            this.GroupManager = factory.CreateGroupManager();
            this.PartyManager = partyfactory.CreatePartyManager();
            this.DIContainer = GetDIInstance();
        }
        private DIRoot GetDIInstance()
        {
            DIRoot root = new DIRoot();
            root = root.InitRoot(
                new DefaultAppSettings(),
                 new ConnectionSettings(),
                this.GetAuthenticationInfo(),
                this.GetAuthenticationInfoProvider(),
                this.GroupManager,
                this.PartyManager);
            root.Container.RegisterInstance<Func<YAEP.Core.Item.Interfaces.IItemManager>>(() =>
            {
                return FactoryUtils.GetItemFactory(this.GetAuthenticationInfo()).CreateItemManager();
            });
            root.Container.RegisterInstance<YAEP.Core.Item.Interfaces.IItemManager>(FactoryUtils.GetItemFactory(this.GetAuthenticationInfo()).CreateItemManager());
            root.Container.RegisterInstance<YAEP.Package.Interfaces.IPackageManager>(FactoryUtils.GetPackageFactory(this.GetAuthenticationInfo()).CreatePackageManager());
            root.Container.RegisterInstance<YAEP.Package.Interfaces.IPackageUomManager>(FactoryUtils.GetPackageFactory(this.GetAuthenticationInfo()).CreatePackageUomManager());
            root.Container.RegisterInstance<YAEP.Core.Party.Interfaces.IPartyManager>(FactoryUtils.GetPartyFactory(this.GetAuthenticationInfo()).CreatePartyManager());
            root.Container.RegisterInstance<IPackageVersionManager>(FactoryUtils.GetPackageFactory(this.GetAuthenticationInfo())
                .CreatePackageVersionManager(new VersionSerialNumberGenerator(root.GetSequenceAgent())));
            root.Container.RegisterInstance<YAEP.WMS.Interfaces.IRefreshDrKnowAll>(new RefreshDrKnowAll());
            return root;
        }
        protected APIResult<T> GetSuccessResult<T>(T ResponseObject, string message = "", bool iscomplete = true)
        {
            APIResult<T> result = new APIResult<T>();
            result.IsComplete = iscomplete;
            result.ResponseTime = DateTime.Now;
            result.Message = message;
            result.Data = ResponseObject;
            return result;
        }
        protected APIResult<string> GetSuccessResult()
        {
            APIResult<string> result = new APIResult<string>();
            result.IsComplete = true;
            result.ResponseTime = DateTime.Now;
            result.Data = "";
            return result;
        }
        protected IHttpActionResult GetFailureResult(int ErrorCode, string ErrorMessage)
        {
            APIResult<string> result = new APIResult<string>();
            result.IsComplete = false;
            result.Code = ErrorCode;
            result.Message = ErrorMessage;
            result.ResponseTime = DateTime.Now;
            return Content(HttpStatusCode.BadRequest, result);
        }
        protected IHttpActionResult GetFailureResult<T>(T ResponseObject, string message = "", bool iscomplete = true)
        {
            APIResult<T> result = new APIResult<T>();
            result.IsComplete = iscomplete;
            result.ResponseTime = DateTime.Now;
            result.Message = message;
            result.Data = ResponseObject;
            return Content(HttpStatusCode.BadRequest, result);
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="errorCode"></param>
        /// <returns></returns>
        protected IHttpActionResult GetDataNotFoundResult(int errorCode = -1)
        {
            APIResult<string> result = new APIResult<string>();
            result.IsComplete = false;
            result.Code = errorCode;
            result.Message = Resource.COMMON_DATA_NOT_FOUND;
            result.ResponseTime = DateTime.Now;
            return Content(HttpStatusCode.OK, result);
        }
        protected IHttpActionResult GetFailureResult<T>(int ErrorCode, string ErrorMessage, T obj)
        {
            APIResult<T> result = new APIResult<T>();
            result.IsComplete = false;
            result.Code = ErrorCode;
            result.Message = ErrorMessage;
            result.Data = obj;
            result.ResponseTime = DateTime.Now;
            return Content(HttpStatusCode.OK, result);
        }
        protected IdentityFactory GetIdentityFactory()
        {
            return this._IdentityFactory.Value;
        }
        protected PartyFactory GetPartyFactory()
        {
            return this._PartyFactory.Value;
        }
        protected DIRoot DIContainer { get; private set; }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        protected IAuthenticationInfo GetAuthenticationInfo()
        {
            return this.Request?.GetAuthenticationInfo();
        }
        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        protected IAuthenticationProvider GetAuthenticationInfoProvider()
        {
            return new AuthenticationInfoProvider(this.GetAuthenticationInfo());
        }
        protected bool IsLegalGuid(Guid? guid)
        {
            return guid.HasValue || (guid.HasValue && guid.Value != Guid.Empty);
        }

        #region Group / Customer 共用解析

        /// <summary>
        /// 取得 token 使用者所屬的群組清單。
        /// </summary>
        protected IEnumerable<Guid> getGroupsByUser()
        {
            var authInfo = this.GetAuthenticationInfo();
            var manager = this.GetIdentityFactory().CreateGroupManager();
            var result = manager.GetGroupKeysByUser(authInfo.UID);
            if (result.Success)
            {
                return result.Content;
            }
            return null;
        }

        /// <summary>
        /// 取得 token 使用者的第一個群組（預設群組）。
        /// </summary>
        protected Guid getDefaultGroupUID()
        {
            var groups = this.getGroupsByUser();
            return groups?.FirstOrDefault() ?? Guid.Empty;
        }

        /// <summary>
        /// 取得 token 使用者的「公司層」群組 (GroupTypes.CorporateCompany=200)。
        /// 主檔(產品/分類)應掛公司層，整間公司各 team 才共用得到；不可用 getDefaultGroupUID()，
        /// 那支 FirstOrDefault 可能取到 team(800)/warehouse(400) 而把主檔掛錯層。
        /// 解析順序：① 使用者直接所屬的公司層群組 → ② 從第一個群組沿 ParentUID 往上爬到公司層
        /// → ③ 都找不到才退回第一個群組(不擋流程)。找不到任何群組回 Guid.Empty。
        /// </summary>
        protected Guid getCompanyGroupUID()
        {
            // ① 直接拿公司層群組
            var company = this.GetAuthenticationInfo()
                              .GetGroupKeys(GroupTypes.CorporateCompany)?.FirstOrDefault() ?? Guid.Empty;
            if (company != Guid.Empty)
            {
                return company;
            }

            // ② 從第一個群組沿 ParentUID 往上爬到公司層
            var groups = this.getGroupsByUser()?.ToList();
            if (groups == null || groups.Count == 0)
            {
                return Guid.Empty;
            }

            var cur = Cache.DrKnowAll.GetGroup(groups[0]);
            int guard = 0;
            while (cur != null && cur.Type != (int)GroupTypes.CorporateCompany && guard++ < 20)
            {
                cur = (cur.ParentUID.HasValue && cur.ParentUID.Value != Guid.Empty)
                    ? Cache.DrKnowAll.GetGroup(cur.ParentUID.Value)
                    : null;
            }
            if (cur != null && cur.Type == (int)GroupTypes.CorporateCompany)
            {
                return cur.UID;
            }

            // ③ 退回第一個群組(不擋流程)
            return groups[0];
        }

        /// <summary>
        /// 以客戶代碼（CustomerPartyName = Party.ID）在指定群組內解析客戶 Party。
        /// 找不到回 null；同群組內客戶代碼應唯一，多筆取第一筆。
        /// </summary>
        protected YAEP.Core.Party.Interfaces.Models.IPartyModel getCustomer(Guid groupUID, string customerPartyName)
        {
            if (groupUID == Guid.Empty || String.IsNullOrWhiteSpace(customerPartyName))
            {
                return null;
            }

            var partyManager = this.GetPartyFactory().CreatePartyManager();
            var searchPartyParameters = this.GetPartyFactory().CreatePartyParameter();
            searchPartyParameters.PartyTypeCategory = YAEP.Core.Party.Constants.PartyTypeCategories.Customer;
            if (searchPartyParameters.ListOfGroupUID == null)
            {
                searchPartyParameters.ListOfGroupUID = new List<Guid>();
            }
            searchPartyParameters.ListOfGroupUID.Add(groupUID);
            searchPartyParameters.ID = customerPartyName;

            var searchPartyResult = partyManager.GetParties(searchPartyParameters);
            if (searchPartyResult.Success)
            {
                return searchPartyResult.Content?.FirstOrDefault();
            }

            return null;
        }

        #endregion
        protected string AntiXSSEncode(string content)
        {
            return Sanitizer.GetSafeHtmlFragment(content);
        }
        protected T AntiXSSEncode<T>(T obj) where T : class
        {
            try
            {
                if (obj != null)
                {
                    var array = obj.GetType()
                            .GetInterfaces()
                            .Where(t => t.IsGenericType
                            && t.GetGenericTypeDefinition() == typeof(IEnumerable<>));

                    if (array.Count() == 0)
                    {
                        var props = obj.GetType().GetProperties();
                        foreach (var item in props)
                        {
                            if (item.PropertyType == typeof(string))
                            {

                                var getter = item.GetValueGetter<T>();
                                var setter = item.GetValueSetter<T>();
                                var value = Convert.ToString(getter(obj));
                                value = HttpUtility.UrlDecode(HttpUtility.HtmlDecode(value));
                                setter(obj, this.AntiXSSEncode(value));
                            }
                        }
                    }
                    else
                    {
                        var _array = obj as IEnumerable<dynamic>;
                        foreach (var item in _array)
                        {
                            this.AntiXSSEncode(item);
                        }

                    }

                }
                return obj as T;
            }
            catch
            {
                return obj;
            }
        }

    }
}