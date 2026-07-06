using System;
using System.Collections.Generic;
using System.Linq;
using YAEP.WMS.Cache.Redis.Controllers;

namespace YAEP.WMS.Cache.Redis
{
    /// <summary>
    /// 全知博士
    /// </summary>
    public static partial class DrKnowAll
    {
        static DrKnowAll()
        {
            setReloadDelegate();
            setForgetDelegate();
        }

        #region Core Methods

        /// <summary>
        /// 
        /// </summary>
        /// <param name="key"></param>
        public static bool Reload(DrKnowAllKeys key = DrKnowAllKeys.ALL)
        {
            if (key == DrKnowAllKeys.ALL)
            {
                return ReloadKeys(ReloadMappings.Keys.ToList());
            }
            // 單一 key(如 RefreshDrKnowAll 更新單筆主檔後刷新)：不動 reload-status 追蹤
            // (那是給大批/scope 維護重整監看用)。
            try
            {
                Forget(key);
                ReloadMappings[key].Invoke();
            }
            catch (Exception ex)
            {
                return false;
            }
            return true;
        }

        /// <summary>
        /// 帶進度追蹤的「多 key 重整」：逐 key Forget+Reload，個別失敗 try/catch 後仍走完。
        /// 給 Reload(ALL) 與 API 的 scope(分組/多選)重整共用 → Status 進度對部分重整也有效。
        /// 只處理有 reload mapping 的 key(其餘略過，如 Role/Resource/ALL)。回傳是否全部成功。
        /// </summary>
        public static bool ReloadKeys(IList<DrKnowAllKeys> keys)
        {
            var targets = (keys ?? new List<DrKnowAllKeys>())
                .Where(k => ReloadMappings.ContainsKey(k))
                .ToList();
            bool allOk = true;
            ReloadStatus_BeginAll(targets.Count);
            foreach (var k in targets)
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                bool ok = true;
                try
                {
                    ReloadStatus_BeginKey(k.ToString());
                    Forget(k);
                    ReloadMappings[k].Invoke();
                }
                catch (Exception ex)
                {
                    ok = false;
                    allOk = false;
                }
                finally
                {
                    sw.Stop();
                    ReloadStatus_EndKey(k.ToString(), sw.ElapsedMilliseconds, ok);
                }
            }
            ReloadStatus_EndAll();
            return allOk;
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="key"></param>
        public static void Forget(DrKnowAllKeys key = DrKnowAllKeys.ALL)
        {
            if (key == DrKnowAllKeys.ALL)
            {
                foreach (var mapping in ForgetMappings)
                {
                    try
                    {
                        mapping.Value.Invoke();
                    }
                    catch (Exception ex)
                    {

                    }
                }
            }
            else
            {
                try
                {
                    ForgetMappings[key].Invoke();
                }
                catch (Exception ex)
                {

                }
            }
        }

        /// <summary>
        /// 
        /// </summary>  
        private readonly static Dictionary<DrKnowAllKeys, Action> ReloadMappings = new Dictionary<DrKnowAllKeys, Action>();
        /// <summary>
        /// 
        /// </summary>
        private static void setReloadDelegate()
        {
            ReloadMappings.Add(DrKnowAllKeys.Country, () => GetCountry());
            ReloadMappings.Add(DrKnowAllKeys.State, () => GetState());
            ReloadMappings.Add(DrKnowAllKeys.City, () => GetCity());
            ReloadMappings.Add(DrKnowAllKeys.Zip, () => GetZip());
            ReloadMappings.Add(DrKnowAllKeys.Group, () => GetGroup());
            ReloadMappings.Add(DrKnowAllKeys.User, () => GetUser());
            ReloadMappings.Add(DrKnowAllKeys.Customer, () => GetCustomer());
            ReloadMappings.Add(DrKnowAllKeys.Warehouse, () => GetWarehouse());

            // Product
            ReloadMappings.Add(DrKnowAllKeys.ProductCategory, () => ReloadProductCategory());
            ReloadMappings.Add(DrKnowAllKeys.ProductCategoryRelation, () => ReloadProductCategoryRelation());
            ReloadMappings.Add(DrKnowAllKeys.Product, () => ReloadAllProduct());

            // Package
            ReloadMappings.Add(DrKnowAllKeys.PackageUom, () => ReloadPackageUom());
            ReloadMappings.Add(DrKnowAllKeys.PackageVersion, () => ReloadPackageVersion());
            ReloadMappings.Add(DrKnowAllKeys.Package, () => ReloadPackage());
        }

        /// <summary>
        /// 
        /// </summary>
        private readonly static Dictionary<DrKnowAllKeys, Action> ForgetMappings = new Dictionary<DrKnowAllKeys, Action>();
        /// <summary>
        /// 
        /// </summary>
        private static void setForgetDelegate()
        {
            ForgetMappings.Add(DrKnowAllKeys.Country, () => (Rc.Country).DeleteAll());
            ForgetMappings.Add(DrKnowAllKeys.State, () => (Rc.State).DeleteAll());
            ForgetMappings.Add(DrKnowAllKeys.City, () => (Rc.City).DeleteAll());
            ForgetMappings.Add(DrKnowAllKeys.Zip, () => (Rc.Zip).DeleteAll());
            ForgetMappings.Add(DrKnowAllKeys.Group, () => (Rc.Group).DeleteAll());
            ForgetMappings.Add(DrKnowAllKeys.User, () => (Rc.User).DeleteAll());
            ForgetMappings.Add(DrKnowAllKeys.Customer, () => (Rc.Customer).DeleteAll());
            ForgetMappings.Add(DrKnowAllKeys.Warehouse, () => (Rc.Warehouse).DeleteAll());

            // Product
            ForgetMappings.Add(DrKnowAllKeys.ProductCategory, () => (Rc.ProductCategory).DeleteAll());
            ForgetMappings.Add(DrKnowAllKeys.ProductCategoryRelation, () => (Rc.ProductCategoryRelation).DeleteAll());
            ForgetMappings.Add(DrKnowAllKeys.Product, () => (Rc.Product).DeleteAll());

            // Package
            ForgetMappings.Add(DrKnowAllKeys.PackageUom, () => (Rc.PackageUom).DeleteAll());
            ForgetMappings.Add(DrKnowAllKeys.PackageVersion, () => (Rc.PackageVersion).DeleteAll());
            ForgetMappings.Add(DrKnowAllKeys.Package, () => (Rc.Package).DeleteAll());
        }

        #endregion

        /// <summary>
        /// 
        /// </summary>
        public static bool IsInitialized
        {
            get
            {
                return CheckIsInitialized();
            }
            set
            {
                SetIsInitialized(value);
            }
        }


        private static bool CheckIsInitialized()
        {
            var controller = Rc.Board;
            var boardData = controller.RetrieveAll();
            return (boardData?.Any(b => b.ID.Equals("IsInitialized") && b.IsLoaded) ?? false);

        }
        private static void SetIsInitialized(bool isInitialized)
        {
            var controller = Rc.Board;
            controller.SetLoaded("IsInitialized", isInitialized);
        }
    }

}