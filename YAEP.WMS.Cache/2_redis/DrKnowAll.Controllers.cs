using YAEP.WMS.Cache.Redis.Controllers;

namespace YAEP.WMS.Cache.Redis
{
    /// <summary>
    /// DrKnowAll 共用的 Redis controller 單例。
    /// 原本 DrKnowAll 每次呼叫都 new 一個 controller → 每個 controller 一個 agent/連線池，
    /// 用完不重用也不釋放 → Redis 連線洩漏(max number of clients reached)。
    /// 改為「每型別一個 static 單例、全程重用」(ServiceStack PooledRedisClientManager 本即設計給單例共享、執行緒安全)。
    /// </summary>
    internal static class Rc
    {
        internal static readonly BoardRedisController Board = new BoardRedisController();
        internal static readonly CityRedisController City = new CityRedisController();
        internal static readonly CountryRedisController Country = new CountryRedisController();
        internal static readonly CustomerRedisController Customer = new CustomerRedisController();
        internal static readonly GroupRedisController Group = new GroupRedisController();
        internal static readonly PackageRedisController Package = new PackageRedisController();
        internal static readonly PackageUomRedisController PackageUom = new PackageUomRedisController();
        internal static readonly PackageVersionRedisController PackageVersion = new PackageVersionRedisController();
        internal static readonly ProductCategoryRedisController ProductCategory = new ProductCategoryRedisController();
        internal static readonly ProductCategoryRelationRedisController ProductCategoryRelation = new ProductCategoryRelationRedisController();
        internal static readonly ProductRedisController Product = new ProductRedisController();
        internal static readonly StateRedisController State = new StateRedisController();
        internal static readonly UserRedisController User = new UserRedisController();
        internal static readonly UserResourcePermissionRedisController UserResourcePermission = new UserResourcePermissionRedisController();
        internal static readonly WarehouseRedisController Warehouse = new WarehouseRedisController();
        internal static readonly ZipRedisController Zip = new ZipRedisController();
    }
}
