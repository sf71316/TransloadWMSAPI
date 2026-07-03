using System;
using System.Collections.Generic;
using System.Linq;
using YAEP.Interfaces;
using YAEP.Utilities;
using YAEP.WMS.Cache.Redis;
using YAEP.WMS.Constant.Enums;
using YAEP.WMS.Interfaces;

namespace YAEP.WMS.BLL.Manager
{
    public partial class ManifestManager
    {
        /// <summary>語系化訊息(依 Resource.Culture，由 Global.asax 依 Accept-Language 設定)。args 有給則套 string.Format。</summary>
        private static string LocMsg(string key, params object[] args)
        {
            var s = YAEP.WMS.Language.Resources.Resource.ResourceManager.GetString(key, YAEP.WMS.Language.Resources.Resource.Culture) ?? key;
            return (args != null && args.Length > 0) ? string.Format(s, args) : s;
        }

        /// <summary>
        /// 「1 個指定包裝層(packageUID) = 幾件(Each/葉節點)」的換算係數：從該節點往子層走、連乘 child.Quantity。
        /// 與 TransloadController.AddProduct 回傳 QtyPerPackage 的走法一致。取不到包裝樹則回 1(保底)。
        /// </summary>
        private static int TransloadPackageEachFactor(Guid itemUID, Guid? packageUID)
        {
            if (!packageUID.HasValue || packageUID.Value == Guid.Empty || itemUID == Guid.Empty) return 1;
            var nodes = (DrKnowAll.GetPackageByItem(itemUID) ?? Enumerable.Empty<YAEP.WMS.Cache.Models.PackageCacheModel>())
                .Where(p => p != null && p.Status > 0).ToList();
            int factor = 1;
            var cur = nodes.FirstOrDefault(n => n.UID == packageUID.Value);
            while (cur != null)
            {
                var child = nodes.FirstOrDefault(z => z.ParentUID == cur.UID);
                if (child == null) break;
                factor *= (child.Quantity <= 0 ? 1 : child.Quantity);
                cur = child;
            }
            return factor;
        }

        /// <summary>
        /// Transload 收貨單唯讀明細：依櫃(Vessel.RefNo) 分組，列每櫃 + 每櫃下的 SKU/數量/UOM。
        /// Loading/Stackable 取自 Vessel(容器層)，整櫃共用。DB 查詢在 TransloadReadRepository。
        /// 回應形狀：{ RefNo, Containers:[{ ConNo, SealNo, ArrivalDate, ContainerSize, Weight, Volume,
        ///            Items:[{ SKU, ItemName, Qty, UOM, LoadingType, StackableType }] }] }
        /// </summary>
        public IActionResult<dynamic> GetManifestDetail(string refNo)
        {
            var rs = ActionResultTemplates.Result<dynamic>();
            if (string.IsNullOrEmpty(refNo))
            {
                rs.Success = false;
                rs.Message = LocMsg("COMMON_INCORRECT_PARAMETERS");
                return rs;
            }

            var rows = this.TransloadReadRepository.GetManifestDetailRows(refNo);
            if (!rows.Success)
            {
                rs.Success = false;
                rs.Message = rows.Message;
                return rs;
            }

            var containers = rows.Content.GroupBy(r => r.ConNo).Select(g =>
            {
                var h = g.First(); // 櫃層屬性（同櫃共用）
                return new
                {
                    ConNo = g.Key,
                    SealNo = h.SealNo,
                    ArrivalDate = h.ArrivalDate.HasValue ? h.ArrivalDate.Value.ToString("yyyy-MM-dd") : null,
                    ContainerSize = h.ContainerSize,
                    Weight = h.Weight,
                    Volume = h.Volume,
                    Items = g.Select(r => new
                    {
                        SKU = r.SKU,
                        ItemName = r.ItemName,
                        Qty = r.Qty,
                        UOM = string.IsNullOrEmpty(r.UOM) ? "Each" : r.UOM,
                        // 即時剩餘可出量(件數)：Qty 是該 payload 以自身包裝層計的剩餘(已扣先前出貨)，
                        // ×「該包裝層=幾件」換算成 Each，供出貨指定來源直接顯示/帶入。
                        AvailableEach = r.Qty * TransloadPackageEachFactor(r.ItemUID, r.PackageUID),
                        LoadingType = h.LoadingType,   // 採乙：Loading/Stackable 取自該櫃 Vessel
                        StackableType = h.StackableType,
                        PayloadUID = r.PayloadUID,     // 出貨指定來源用(每列=一個 onhand Stock payload)
                        StorageQty = r.StorageQty,     // per-SKU 儲位數量(WMS_Vessel_Manifest)
                        StorageUOM = r.StorageUOM,
                        StorageUOMName = (r.StorageUOM.HasValue && r.StorageUOM.Value != Guid.Empty)
                            ? DrKnowAll.GetPackageUom(r.StorageUOM.Value)?.Name : null,
                    }).ToList(),
                };
            }).ToList();

            // 表頭(Tab1 唯讀建立畫面用)：同張 manifest 各列重複，取第一筆即可。客戶/倉名由 DrKnowAll 解析。
            // DC(Division) 與 Chassis Days 不存於 WMS(建立時送 T2)，故不回——前端標示「未保存於 WMS」。
            var head = rows.Content.FirstOrDefault();
            rs.Content = new
            {
                RefNo = refNo,
                ManifestName = head?.ManifestName,
                CustomerUID = head?.PartyUID,
                CustomerName = head != null ? DrKnowAll.GetCustomer(head.PartyUID)?.Name : null,
                WarehouseUID = head?.WarehouseUID,
                WarehouseName = head != null ? DrKnowAll.GetWarehouse(head.WarehouseUID)?.Name : null,
                Description = head?.Description,
                Containers = containers
            };
            rs.Success = true;
            return rs;
        }

        /// <summary>
        /// 收貨原始明細(Inbound detail Tab1)：依 manifestUID 取收貨工單資料(收量)，組與 GetManifestDetail 一致的櫃/SKU 結構。
        /// 出清後仍顯示(資料源＝WorkOrder_Payload，不看在庫)。供唯讀檢視；不含 Outbound 來源用的 AvailableEach/PayloadUID。
        /// </summary>
        public IActionResult<dynamic> GetManifestReceivedDetail(Guid manifestUID)
        {
            var rs = ActionResultTemplates.Result<dynamic>();
            var rows = this.TransloadReadRepository.GetManifestReceivedRows(manifestUID);
            if (!rows.Success)
            {
                rs.Success = false;
                rs.Message = rows.Message;
                return rs;
            }

            var today = DateTime.Now.Date;
            var containers = rows.Content.GroupBy(r => r.ConNo).Select(g =>
            {
                var h = g.First();
                // 實際入庫時間(Putaway Date)：該櫃各 SKU 收貨完成寫入的 ReceivedDate 取最早；未完工則 null。
                var putaway = g.Min(r => r.ReceivedDate);
                return new
                {
                    ConNo = g.Key,
                    SealNo = h.SealNo,
                    ArrivalDate = h.ArrivalDate.HasValue ? h.ArrivalDate.Value.ToString("yyyy-MM-dd") : null,
                    PutawayDate = putaway.HasValue ? putaway.Value.ToString("yyyy-MM-dd") : null,
                    ContainerSize = h.ContainerSize,
                    Weight = h.Weight,
                    Volume = h.Volume,
                    Items = g.Select(r => new
                    {
                        SKU = r.SKU,
                        ItemName = r.ItemName,
                        Qty = r.Qty,   // 收量(WorkOrder_Payload)
                        UOM = string.IsNullOrEmpty(r.UOM) ? "Each" : r.UOM,
                        LoadingType = h.LoadingType,
                        StackableType = h.StackableType,
                        StorageQty = r.StorageQty,
                        StorageUOM = r.StorageUOM,
                        StorageUOMName = (r.StorageUOM.HasValue && r.StorageUOM.Value != Guid.Empty)
                            ? DrKnowAll.GetPackageUom(r.StorageUOM.Value)?.Name : null,
                        // aging：還有庫存 → now−起算日；起算日 = SettledDate(最晚結算日，有則優先) → ArrivalDate(實際入倉日，使用者輸入) → ReceivedDate → PayloadCreatedOn(舊資料 fallback)。
                        // 有結算 → 只算最後結算後的未結算天數。無庫存 → 0。ArrivalDate 可能是未來日 → 負數 clamp 0。
                        AgingDays = ((r.OnhandQty ?? 0) > 0 && (r.SettledDate ?? r.ArrivalDate ?? r.ReceivedDate ?? r.PayloadCreatedOn).HasValue)
                            ? Math.Max(0, (today - (r.SettledDate ?? r.ArrivalDate ?? r.ReceivedDate ?? r.PayloadCreatedOn).Value.Date).Days) : 0,
                    }).ToList(),
                };
            }).ToList();

            var head = rows.Content.FirstOrDefault();
            rs.Content = new
            {
                ManifestUID = manifestUID,
                ManifestName = head?.ManifestName,
                CustomerUID = head?.PartyUID,
                CustomerName = head != null ? DrKnowAll.GetCustomer(head.PartyUID)?.Name : null,
                WarehouseUID = head?.WarehouseUID,
                WarehouseName = head != null ? DrKnowAll.GetWarehouse(head.WarehouseUID)?.Name : null,
                Description = head?.Description,
                Containers = containers
            };
            rs.Success = true;
            return rs;
        }

        /// <summary>
        /// 某 inbound 收貨單(RefNo)的貨出庫狀況(Tab2)：DAL 追蹤鏈回 raw 列，此處把包裝層出貨量換算成件數，
        /// 再依「出貨單(ShipOrderNo)+SKU」彙總。回 flat 列(前端依 ShipOrderNo 分組顯示)。
        /// </summary>
        public IActionResult<dynamic> GetManifestOutboundStatus(Guid manifestUID)
        {
            var rs = ActionResultTemplates.Result<dynamic>();
            if (manifestUID == Guid.Empty)
            {
                rs.Success = false;
                rs.Message = LocMsg("COMMON_INCORRECT_PARAMETERS");
                return rs;
            }
            var rowsRs = this.TransloadReadRepository.GetManifestOutboundRows(manifestUID);
            if (!rowsRs.Success)
            {
                rs.Success = false;
                rs.Message = rowsRs.Message;
                return rs;
            }
            var rows = (rowsRs.Content ?? Enumerable.Empty<ITransloadManifestOutboundRow>()).ToList();

            // 以產品(SKU)為主：每列＝該 SKU 出到某張出貨單某包裝層、某收貨批的數量+UOM。
            // 前端依 SKU 分組，列出 日期/單號/數量/UOM/aging(在倉天數 dwell=ShipDate−該批 ReceivedDate，各批分別計)。
            var data = rows
                .Select(r => new
                {
                    SKU = r.SKU,
                    ItemName = r.ItemName,
                    ShipOrderNo = r.ShipOrderNo,
                    OutManifestUID = r.OutManifestUID,
                    ShipDate = r.ShipDate.HasValue ? r.ShipDate.Value.ToString("yyyy-MM-dd") : null,
                    AgingDays = r.AgingDays,
                    Carrier = r.Carrier,
                    TrackingNumber = r.TrackingNumber,
                    Qty = r.ShippedQtyPkg,
                    UOM = string.IsNullOrEmpty(r.UOM) ? "Each" : r.UOM
                })
                .OrderBy(x => x.SKU).ThenBy(x => x.ShipDate).ThenBy(x => x.ShipOrderNo)
                .ToList();

            rs.Content = data;
            rs.Success = true;
            return rs;
        }

        /// <summary>
        /// 結算回寫(T2→WMS)：批次以 VesselManifestUID 為 key upsert 結算歷程(幂等鍵 vm+SettledDate)。
        /// 操作者帳號取自 AuthProvider(controller 端 OverrideOperator 已把 auth.Account 設成 CreatedBy)。
        /// 逐筆獨立(一筆失敗不擋其他)，回每筆 { VesselManifestUID, Onhand(結算當下在庫量), Success, Message }。
        /// </summary>
        public IActionResult<dynamic> UpsertSettlements(IEnumerable<TransloadSettlementInput> items)
        {
            var rs = ActionResultTemplates.Result<dynamic>();
            var list = (items ?? Enumerable.Empty<TransloadSettlementInput>()).ToList();
            if (list.Count == 0)
            {
                rs.Success = false;
                rs.Message = LocMsg("COMMON_INCORRECT_PARAMETERS");
                return rs;
            }
            var op = this.AuthProvider?.GetAuthenticationInfo()?.Account;
            var results = new List<object>();
            foreach (var s in list)
            {
                if (s == null || s.VesselManifestUID == Guid.Empty)
                {
                    results.Add(new { VesselManifestUID = s?.VesselManifestUID ?? Guid.Empty, Onhand = -1, Success = false, Message = "Invalid VesselManifestUID" });
                    continue;
                }
                // 整包傳入(含 InvoiceUID + DailyDetails 開票逐日快照，明細整批覆蓋)。
                // 每筆一短交易：表頭 upsert＋舊明細刪除＋新明細寫入 all-or-nothing——中途失敗整筆回滾，
                // 不會留下「表頭已入帳、快照缺漏」的半套資料；逐筆獨立語意不變(該筆回滾不影響其他筆)。
                IActionResult<int> up;
                try
                {
                    this.DbEntities.BeginTranaction(System.Data.IsolationLevel.Snapshot);
                    up = this.TransloadReadRepository.UpsertSettlement(s, op);
                    if (up.Success)
                    {
                        this.CommitTransaction();
                    }
                    else
                    {
                        this.RollbackTransaction();
                    }
                }
                catch (Exception ex)
                {
                    this.RollbackTransaction();
                    up = ActionResultTemplates.Result<int>();
                    up.Success = false;
                    up.Message = ex.Message;
                    up.Content = -1;
                }
                results.Add(new
                {
                    VesselManifestUID = s.VesselManifestUID,
                    Onhand = up.Content,                 // 結算當下在庫量；-1=vm 不存在
                    Success = up.Success,
                    Message = up.Success ? null : up.Message
                });
            }
            rs.Content = results;
            rs.Success = true;
            return rs;
        }

        /// <summary>
        /// 作廢結算(T2 刪發票)：依 SourceRef 軟刪該發票所有結算列(Status=0)。操作者取自 AuthProvider。
        /// 回 { SourceRef, VoidedCount }；因 aging 查詢皆 Status&gt;0，作廢後相關 vm 的 aging 自動退回上一次有效結算/ReceivedDate。
        /// </summary>
        public IActionResult<dynamic> VoidSettlement(string sourceRef)
        {
            var rs = ActionResultTemplates.Result<dynamic>();
            if (string.IsNullOrWhiteSpace(sourceRef))
            {
                rs.Success = false;
                rs.Message = LocMsg("COMMON_INCORRECT_PARAMETERS");
                return rs;
            }
            var op = this.AuthProvider?.GetAuthenticationInfo()?.Account;
            var vr = this.TransloadReadRepository.VoidSettlement(sourceRef, op);
            if (!vr.Success)
            {
                rs.Success = false;
                rs.Message = vr.Message;
                return rs;
            }
            rs.Content = new { SourceRef = sourceRef, VoidedCount = vr.Content };
            rs.Success = true;
            return rs;
        }

        /// <summary>
        /// Inbound Detail「Inventory」Tab：依 manifestUID 列每 VesselManifest(收貨行/計費 key) 的
        /// Item#/UOM/Onhand/未結算 AgingDays/已結算天數/已結算 StorageFee/最晚結算日/Pallet 尺寸。
        /// 預估 StorageFee 由前端用 (Pallet 尺寸, startDate=BillingStartDate, endDate=now, 已結算天數) 呼叫 T2 取單價後 ×Onhand。
        /// AgingDays(未結算) = 還有庫存 → now − COALESCE(最晚結算日, ArrivalDate, ReceivedDate)；無庫存 → 0；負數 clamp 0。
        /// </summary>
        public IActionResult<dynamic> GetManifestInventory(Guid manifestUID)
        {
            var rs = ActionResultTemplates.Result<dynamic>();
            if (manifestUID == Guid.Empty)
            {
                rs.Success = false;
                rs.Message = LocMsg("COMMON_INCORRECT_PARAMETERS");
                return rs;
            }
            var rowsRs = this.TransloadReadRepository.GetManifestInventoryRows(manifestUID);
            if (!rowsRs.Success)
            {
                rs.Success = false;
                rs.Message = rowsRs.Message;
                return rs;
            }
            var rows = (rowsRs.Content ?? Enumerable.Empty<ITransloadManifestInventoryRow>()).ToList();
            var today = DateTime.Now.Date;

            var items = rows.Select(r =>
            {
                var start = r.LastSettledDate ?? r.ArrivalDate ?? r.ReceivedDate ?? r.PayloadCreatedOn;   // 未結算段起算日(對齊三介面 fallback；ArrivalDate=實際入倉日優先)
                var aging = (r.Onhand > 0 && start.HasValue) ? Math.Max(0, (today - start.Value.Date).Days) : 0;   // ArrivalDate 可為未來日 → 負數 clamp 0
                return new
                {
                    VesselManifestUID = r.VesselManifestUID,
                    ItemUID = r.ItemUID,
                    SKU = r.SKU,
                    ItemName = r.ItemName,
                    UOM = string.IsNullOrEmpty(r.UOM) ? "Each" : r.UOM,
                    Onhand = r.Onhand,
                    AgingDays = aging,                                  // 未結算天數
                    ReceivedDate = r.ReceivedDate.HasValue ? r.ReceivedDate.Value.ToString("yyyy-MM-dd") : null,
                    // T2 storageFee 的 startDate(free day 起算日，永遠用原始日不用結算日)：ArrivalDate(實際入倉日)優先。
                    BillingStartDate = (r.ArrivalDate ?? r.ReceivedDate ?? r.PayloadCreatedOn).HasValue
                        ? (r.ArrivalDate ?? r.ReceivedDate ?? r.PayloadCreatedOn).Value.ToString("yyyy-MM-dd") : null,
                    LastSettledDate = r.LastSettledDate.HasValue ? r.LastSettledDate.Value.ToString("yyyy-MM-dd") : null,
                    SettledDays = r.SettledDays,                        // 已結算天數(累計)
                    SettledStorageFee = r.SettledStorageFee,           // 已結算金額(T2 回寫加總)
                    // 預估 StorageFee 用：T2 startDate = 最晚結算日 ?? ReceivedDate；endDate = today。
                    EstStartDate = start.HasValue ? start.Value.Date.ToString("yyyy-MM-dd") : null,
                    EstEndDate = today.ToString("yyyy-MM-dd"),
                    // Pallet 層尺寸(供 T2 算價；英吋 + 公分兩套，單位 Phase 0 確認)
                    Length = r.Length,
                    Width = r.Width,
                    Height = r.Height,
                    LengthCM = r.LengthCM,
                    WidthCM = r.WidthCM,
                    HeightCM = r.HeightCM,
                    // 櫃尺寸/型號(T2 lookups UID)；供前端抓 T2 費用，先不顯示。
                    ContainerSize = r.ContainerSize,
                    ContainerType = r.ContainerType,
                };
            }).ToList();

            var head = rows.FirstOrDefault();
            rs.Content = new
            {
                ManifestUID = manifestUID,
                ManifestName = head?.ManifestName,
                CustomerUID = head?.PartyUID,
                CustomerName = head != null ? DrKnowAll.GetCustomer(head.PartyUID)?.Name : null,
                WarehouseUID = head?.WarehouseUID,
                WarehouseName = head != null ? DrKnowAll.GetWarehouse(head.WarehouseUID)?.Name : null,
                Items = items
            };
            rs.Success = true;
            return rs;
        }

        /// <summary>
        /// 倉儲結算 Summary(T2 storage settle 頁)：跨 manifest 每 VesselManifest(計費 key) 一列。
        /// 以 settleDate(結算日，空=今天) 為準：
        ///   Onhand = 結算日在庫。settleDate ≥ 今天 → 直接用現況(含庫存調整，最精確)；回溯 → RecvThru−ShipThru 事件回算
        ///   (既知盲點：拆包就地改量不寫事件，按棧板計費時回溯值有誤差)。
        ///   AgingDays = 未結算天數 = 可計費末日 − COALESCE(最晚結算日, ArrivalDate, ReceivedDate)；
        ///   可計費末日 = 還有庫存 → settleDate；已出清 → 最後出貨日。
        /// 過濾：只列「還沒結算完」= 結算日在庫 &gt; 0，或出清但未結到出清日；已結清/尚未收貨者不列。
        /// 費用(Rate/Free Days/金額)由 T2 端計算，本 API 不提供。
        /// </summary>
        public IActionResult<dynamic> GetStorageSummary(IEnumerable<Guid> customerUIDs, IEnumerable<Guid> warehouseUIDs,
            IEnumerable<Guid> manifestUIDs, DateTime? settleDate)
        {
            var rs = ActionResultTemplates.Result<dynamic>();
            var settle = (settleDate ?? DateTime.Now).Date;
            var today = DateTime.Now.Date;
            var rowsRs = this.TransloadReadRepository.GetStorageSummaryRows(customerUIDs, warehouseUIDs, manifestUIDs, settle);
            if (!rowsRs.Success)
            {
                rs.Success = false;
                rs.Message = rowsRs.Message;
                return rs;
            }
            var rows = (rowsRs.Content ?? Enumerable.Empty<ITransloadStorageSummaryRow>()).ToList();

            var items = rows
                .Select(r =>
                {
                    // 結算日在庫：今日(含未來)用現況；回溯用事件回算(收累計−出累計)。
                    var onhandAtSettle = settle >= today ? r.OnhandNow : Math.Max(0, r.RecvThru - r.ShipThru);
                    // 未結算段起算日(對齊 GetManifestInventory fallback 鏈)。
                    var start = r.LastSettledDate ?? r.ArrivalDate ?? r.ReceivedDate ?? r.PayloadCreatedOn;
                    // 可計費末日：還有庫存算到結算日；出清算到最後出貨日。
                    var billableEnd = onhandAtSettle > 0 ? settle : r.LastShipDate?.Date;
                    var aging = (start.HasValue && billableEnd.HasValue) ? Math.Max(0, (billableEnd.Value - start.Value.Date).Days) : 0;
                    return new { r, onhandAtSettle, start, billableEnd, aging };
                })
                // 尚未收貨(結算日前無實收)不列；出清且已結到出清日(結清)不列。
                .Where(x => x.r.RecvThru > 0)
                .Where(x => x.onhandAtSettle > 0
                    || (x.r.LastShipDate.HasValue && (!x.r.LastSettledDate.HasValue || x.r.LastSettledDate.Value.Date < x.r.LastShipDate.Value.Date)))
                .Select(x =>
                {
                    var r = x.r;
                    return new
                    {
                        // --- Manifest 層 ---
                        ManifestUID = r.ManifestUID,
                        ManifestNo = r.ManifestNo,
                        ManifestName = r.ManifestName,
                        RefNo = r.RefNo,
                        CustomerUID = r.PartyUID,
                        CustomerName = DrKnowAll.GetCustomer(r.PartyUID)?.Name,
                        WarehouseUID = r.WarehouseUID,
                        WarehouseName = DrKnowAll.GetWarehouse(r.WarehouseUID)?.Name,
                        // --- 計費 key / Item ---
                        VesselManifestUID = r.VesselManifestUID,
                        ItemUID = r.ItemUID,
                        SKU = r.SKU,
                        ItemName = r.ItemName,
                        UOM = string.IsNullOrEmpty(r.UOM) ? "Each" : r.UOM,
                        InQty = r.InQty,
                        Onhand = x.onhandAtSettle,                          // 結算日在庫
                        OnhandNow = r.OnhandNow,                            // 現況在庫(參考)
                        AgingDays = x.aging,                                // 未結算天數(到可計費末日)
                        ReceivedDate = r.ReceivedDate.HasValue ? r.ReceivedDate.Value.ToString("yyyy-MM-dd") : null,
                        ArrivalDate = r.ArrivalDate.HasValue ? r.ArrivalDate.Value.ToString("yyyy-MM-dd") : null,
                        // T2 storageFee 的 startDate(free day 起算日，永遠用原始日不用結算日)。
                        BillingStartDate = (r.ArrivalDate ?? r.ReceivedDate ?? r.PayloadCreatedOn).HasValue
                            ? (r.ArrivalDate ?? r.ReceivedDate ?? r.PayloadCreatedOn).Value.ToString("yyyy-MM-dd") : null,
                        LastSettledDate = r.LastSettledDate.HasValue ? r.LastSettledDate.Value.ToString("yyyy-MM-dd") : null,
                        SettledDays = r.SettledDays,
                        SettledStorageFee = r.SettledStorageFee,
                        LastShipDate = r.LastShipDate.HasValue ? r.LastShipDate.Value.ToString("yyyy-MM-dd") : null,
                        // 未結算段區間(顯示/對帳用)：起算日 ~ 可計費末日。
                        EstStartDate = x.start.HasValue ? x.start.Value.Date.ToString("yyyy-MM-dd") : null,
                        EstEndDate = x.billableEnd.HasValue ? x.billableEnd.Value.ToString("yyyy-MM-dd") : null,
                        // Pallet 層尺寸 + 櫃屬性(供 T2 算價)
                        Length = r.Length,
                        Width = r.Width,
                        Height = r.Height,
                        LengthCM = r.LengthCM,
                        WidthCM = r.WidthCM,
                        HeightCM = r.HeightCM,
                        ContainerSize = r.ContainerSize,
                        ContainerType = r.ContainerType,
                    };
                }).ToList();

            rs.Content = new
            {
                SettleDate = settle.ToString("yyyy-MM-dd"),
                Items = items,
            };
            rs.Success = true;
            return rs;
        }

        /// <summary>
        /// 倉儲結算 Daily Detail(T2 storage settle 頁 ② Daily Detail tab)：以 inbound 收貨單角度，
        /// 每產品(VesselManifest，前端下拉) 回兩個資料集，由前端合併顯示、費用由 T2 rate 逐日計算：
        ///   Daily[]    = 計費起算日(ArrivalDate 優先) ~ 結算日 逐日在庫(庫存角度；收累計−出累計)；
        ///   Outbound[] = 出貨事件(日期/出貨單號/量/Carrier/Tracking)，以 VesselManifestUID+Date 關聯回 Daily。
        /// 已知限制：拆包就地改量不寫事件 → 回溯逐日在庫按棧板計時有誤差(按件不受影響)；Daily 尾值應≡結算日在庫可對帳。
        /// </summary>
        public IActionResult<dynamic> GetStorageDailyEvents(Guid manifestUID, DateTime? settleDate)
        {
            var rs = ActionResultTemplates.Result<dynamic>();
            if (manifestUID == Guid.Empty)
            {
                rs.Success = false;
                rs.Message = LocMsg("COMMON_INCORRECT_PARAMETERS");
                return rs;
            }
            var settle = (settleDate ?? DateTime.Now).Date;
            // per-vm meta 與 Summary 同一查詢(欄位語意/結算日過濾一致)；此處單查一張 manifest，cust/wh 不過濾。
            var metaRs = this.TransloadReadRepository.GetStorageSummaryRows(null, null, new[] { manifestUID }, settle);
            var recvRs = this.TransloadReadRepository.GetStorageReceiptEvents(manifestUID);
            var shipRs = this.TransloadReadRepository.GetStorageShipEvents(manifestUID);
            var settledRs = this.TransloadReadRepository.GetStorageSettledDays(manifestUID, settle);
            if (!metaRs.Success || !recvRs.Success || !shipRs.Success || !settledRs.Success)
            {
                rs.Success = false;
                rs.Message = !metaRs.Success ? metaRs.Message : (!recvRs.Success ? recvRs.Message : (!shipRs.Success ? shipRs.Message : settledRs.Message));
                return rs;
            }
            var metas = (metaRs.Content ?? Enumerable.Empty<ITransloadStorageSummaryRow>()).ToList();
            var recvByVm = (recvRs.Content ?? Enumerable.Empty<ITransloadStorageReceiptEventRow>())
                .GroupBy(e => e.VesselManifestUID).ToDictionary(g => g.Key, g => g.OrderBy(e => e.EventDate).ToList());
            var shipByVm = (shipRs.Content ?? Enumerable.Empty<ITransloadStorageShipEventRow>())
                .GroupBy(e => e.VesselManifestUID).ToDictionary(g => g.Key, g => g.OrderBy(e => e.EventDate).ToList());
            // 已結算日明細快照(開票當下存檔)：Paid 段顯示以此為準，不用現行費率重算。
            var settledByVm = (settledRs.Content ?? Enumerable.Empty<ITransloadSettledDayRow>())
                .GroupBy(e => e.VesselManifestUID).ToDictionary(g => g.Key, g => g.OrderBy(e => e.Date).ToList());

            var products = metas.Select(r =>
            {
                var recv = recvByVm.TryGetValue(r.VesselManifestUID, out var _r) ? _r : new List<ITransloadStorageReceiptEventRow>();
                var ship = shipByVm.TryGetValue(r.VesselManifestUID, out var _s) ? _s : new List<ITransloadStorageShipEventRow>();
                // 逐日展開起點 = 計費起算日(ArrivalDate 優先，對齊 BillingStartDate)；防呆：誤 key 的極早日期最多回溯 5 年。
                var start = (r.ArrivalDate ?? r.ReceivedDate ?? r.PayloadCreatedOn)?.Date;
                var floor = settle.AddYears(-5);
                if (start.HasValue && start.Value < floor) start = floor;
                var daily = new List<object>();
                if (start.HasValue && start.Value <= settle)
                {
                    var onhand = 0;
                    var ri = 0; var si = 0;
                    for (var d = start.Value; d <= settle; d = d.AddDays(1))
                    {
                        // 收/出事件皆已依日排序，游標式累加(含 start 前已發生的事件會在第一天一次收斂)。
                        while (ri < recv.Count && recv[ri].EventDate.Date <= d) { onhand += recv[ri].Qty; ri++; }
                        while (si < ship.Count && ship[si].EventDate.Date <= d) { onhand -= ship[si].Qty; si++; }
                        daily.Add(new { Date = d.ToString("yyyy-MM-dd"), Onhand = onhand });
                    }
                }
                return new
                {
                    VesselManifestUID = r.VesselManifestUID,
                    ItemUID = r.ItemUID,
                    SKU = r.SKU,
                    ItemName = r.ItemName,
                    UOM = string.IsNullOrEmpty(r.UOM) ? "Each" : r.UOM,
                    InQty = r.InQty,
                    OnhandNow = r.OnhandNow,
                    ReceivedDate = r.ReceivedDate.HasValue ? r.ReceivedDate.Value.ToString("yyyy-MM-dd") : null,
                    ArrivalDate = r.ArrivalDate.HasValue ? r.ArrivalDate.Value.ToString("yyyy-MM-dd") : null,
                    BillingStartDate = start.HasValue ? start.Value.ToString("yyyy-MM-dd") : null,
                    LastSettledDate = r.LastSettledDate.HasValue ? r.LastSettledDate.Value.ToString("yyyy-MM-dd") : null,   // ≤結算日；前端以此標 Paid 段
                    SettledDays = r.SettledDays,
                    SettledStorageFee = r.SettledStorageFee,
                    // Pallet 層尺寸 + 櫃屬性(T2 逐日算 rate 用，與 Summary 同款)
                    Length = r.Length,
                    Width = r.Width,
                    Height = r.Height,
                    LengthCM = r.LengthCM,
                    WidthCM = r.WidthCM,
                    HeightCM = r.HeightCM,
                    ContainerSize = r.ContainerSize,
                    ContainerType = r.ContainerType,
                    Daily = daily,
                    // 出貨事件同樣只列到結算日(結算日後的出貨不屬本視圖)。
                    Outbound = ship.Where(e => e.EventDate.Date <= settle).Select(e => new
                    {
                        Date = e.EventDate.ToString("yyyy-MM-dd"),
                        ShipOrderNo = e.ShipOrderNo,
                        Qty = e.Qty,
                        Carrier = e.Carrier,
                        TrackingNumber = e.TrackingNumber,
                    }).ToList(),
                    // 已結算日明細快照(Paid 段顯示來源；開票當下的 T2 金額，歷史不漂移)。
                    Settled = (settledByVm.TryGetValue(r.VesselManifestUID, out var _st) ? _st : new List<ITransloadSettledDayRow>())
                        .Select(e => new
                        {
                            Date = e.Date.ToString("yyyy-MM-dd"),
                            DayStatus = e.DayStatus,
                            Onhand = e.Onhand,
                            UOM = e.UOM,
                            Rate = e.Rate,
                            Amount = e.Amount,
                            Cost = e.Cost,
                            CostAmount = e.CostAmount,
                            RunningAmount = e.RunningAmount,
                            RunningCost = e.RunningCost,
                            SettledDate = e.SettledDate.ToString("yyyy-MM-dd"),
                            InvoiceUID = e.InvoiceUID,
                            SourceRef = e.SourceRef,
                        }).ToList(),
                };
            }).ToList();

            var head = metas.FirstOrDefault();
            rs.Content = new
            {
                ManifestUID = manifestUID,
                ManifestNo = head?.ManifestNo,
                ManifestName = head?.ManifestName,
                RefNo = head?.RefNo,
                CustomerUID = head?.PartyUID,
                CustomerName = head != null ? DrKnowAll.GetCustomer(head.PartyUID)?.Name : null,
                WarehouseUID = head?.WarehouseUID,
                WarehouseName = head != null ? DrKnowAll.GetWarehouse(head.WarehouseUID)?.Name : null,
                SettleDate = settle.ToString("yyyy-MM-dd"),
                Products = products,
            };
            rs.Success = true;
            return rs;
        }

        /// <summary>
        /// 客戶/倉名(DrKnowAll) + aging。回與前端 Inbound 頁一致的巢狀 dynamic。Type 固定 Inbound（DAL 已過濾）。
        /// </summary>
        public IActionResult<dynamic> GetTransloadInboundManifestList(IEnumerable<Guid> customerUIDs, IEnumerable<Guid> warehouseUIDs, string key)
        {
            var rs = ActionResultTemplates.Result<dynamic>();
            var rowsRs = this.TransloadReadRepository.GetInboundManifestList(customerUIDs, warehouseUIDs, key);
            if (!rowsRs.Success)
            {
                rs.Success = false;
                rs.Message = rowsRs.Message;
                return rs;
            }
            var rows = (rowsRs.Content ?? Enumerable.Empty<ITransloadManifestAggRow>()).ToList();

            var data = rows.Select(m =>
            {
                var customer = DrKnowAll.GetCustomer(m.PartyUID);
                var whName = m.WarehouseName ?? DrKnowAll.GetWarehouse(m.WarehouseUID)?.Name;
                return new
                {
                    ManifestUID = m.UID,
                    UID = m.UID,
                    m.ManifestNo,
                    m.ManifestName,
                    CustomerUID = m.PartyUID,
                    CustomerName = customer?.Name,
                    m.WarehouseUID,
                    WarehouseName = whName,
                    ConNo = m.RefNo,
                    ConNos = m.ConNos,
                    Status = m.Status,
                    StatusName = ((ManifestStatus)m.Status).ToString(),
                    TypeName = ManifestType.Inbound.ToString(),
                    containerCount = (int?)m.Cnt,
                    totalQty = (int?)m.Qty,
                    UOM = string.IsNullOrEmpty(m.UOM) ? "Each" : m.UOM,
                    totalCartons = (int?)null,
                    totalPallets = (int?)null,
                    ArrivalDate = m.Arr.HasValue ? m.Arr.Value.ToString("yyyy-MM-dd") : null,
                    CreatedBy = m.CreatedBy,
                    CreatedOn = m.CreatedOn?.ToString("yyyy-MM-dd HH:mm"),
                    ModifiedBy = m.ModifiedBy,
                    ModifiedOn = m.ModifiedOn?.ToString("yyyy-MM-dd HH:mm"),
                };
            }).ToList();

            rs.Content = data;
            rs.Success = true;
            return rs;
        }

        /// <summary>
        /// 某料在各櫃/儲位的在庫明細（供 Inventory 頁主從展開）。DB 查詢在 DAL；此處把 Vessel 名去前綴成 ConNo、組回應。
        /// 回 { ConNo, Slot, OnHandPcs, ReceivedDate }。
        /// </summary>
        public IActionResult<dynamic> GetInventoryContainers(Guid itemUID, Guid? warehouseUID, Guid? packageUID)
        {
            var rs = ActionResultTemplates.Result<dynamic>();
            var rowsRs = this.TransloadReadRepository.GetInventoryContainers(itemUID, warehouseUID, packageUID);
            if (!rowsRs.Success)
            {
                rs.Success = false;
                rs.Message = rowsRs.Message;
                return rs;
            }
            // per-container 狀態(item+櫃層級，全包裝；避開拆包錯位)：由異動歷程算 received/onhand 件數後合併。
            var statusByCon = this.buildContainerStatus(itemUID, warehouseUID);
            var data = (rowsRs.Content ?? Enumerable.Empty<ITransloadInventoryContainerRow>()).Select(r => new
            {
                ConNo = string.IsNullOrEmpty(r.Vessel) ? null : r.Vessel.Replace("Vessel ", ""),
                Slot = r.Slot,
                OnHandPcs = r.Qty,
                ReceivedDate = r.Received.HasValue ? r.Received.Value.ToString("yyyy-MM-dd") : null,
                Status = (!string.IsNullOrEmpty(r.Vessel) && statusByCon.TryGetValue(r.Vessel.Replace("Vessel ", ""), out var st)) ? st : "IN_STORAGE",
            }).ToList();
            rs.Content = data;
            rs.Success = true;
            return rs;
        }

        /// <summary>
        /// 每櫃狀態(item+櫃層級)：由 WMS_Payload_TransactionLog 算 — 同櫃各筆 QtyAfterTX 換算件數，
        /// 加總全部=淨在庫、僅收貨(1102100)=原收量，再 DeriveStorageStatus 合併。回 dict ConNo→狀態。
        /// 全包裝加總可避開「拆包(pallet→each)」造成的單包裝錯位。
        /// </summary>
        private Dictionary<string, string> buildContainerStatus(Guid itemUID, Guid? warehouseUID)
        {
            var map = new Dictionary<string, string>();
            var histRs = this.TransloadReadRepository.GetPayloadHistory(itemUID, warehouseUID, null);
            if (histRs == null || !histRs.Success || histRs.Content == null) return map;
            var received = new Dictionary<string, int>();
            var onhand = new Dictionary<string, int>();
            foreach (var h in histRs.Content)
            {
                if (string.IsNullOrEmpty(h.ConNo)) continue;
                int pcs = ToPiecesSigned(h.ToPackageUID, h.Qty);
                onhand[h.ConNo] = (onhand.TryGetValue(h.ConNo, out var o) ? o : 0) + pcs;
                if (h.Type == 1102100) received[h.ConNo] = (received.TryGetValue(h.ConNo, out var rcv) ? rcv : 0) + pcs;
            }
            var keys = new HashSet<string>(received.Keys);
            keys.UnionWith(onhand.Keys);
            foreach (var k in keys)
            {
                int recv = received.TryGetValue(k, out var rv) ? rv : 0;
                int onh = onhand.TryGetValue(k, out var ov) ? ov : 0;
                map[k] = DeriveStorageStatus(recv, onh);
            }
            return map;
        }

        /// <summary>原生包裝單位數 → 件數，保留正負號(出貨為負)。0/空包裝直接回原值。</summary>
        private int ToPiecesSigned(Guid packageUID, int qty)
        {
            if (qty == 0 || packageUID == Guid.Empty) return qty;
            int sign = qty < 0 ? -1 : 1;
            return sign * ToPieces(packageUID, System.Math.Abs(qty));
        }

        /// <summary>
        /// GetInventory #4：在庫櫃屬性列（passthrough 到 DAL）。Controller 端依 item+倉 聚合代表櫃。
        /// </summary>
        public IActionResult<System.Collections.Generic.Dictionary<string, int>> GetMasterDataDbCounts()
        {
            return this.TransloadReadRepository.GetMasterDataDbCounts();
        }

        public IActionResult<IEnumerable<ITransloadInventoryVesselAttrRow>> GetInventoryVesselAttrs(Guid[] itemUIDs)
        {
            return this.TransloadReadRepository.GetInventoryVesselAttrs(itemUIDs);
        }

        /// <summary>
        /// GetInventory #1(以 PayLoad 為準)：依 (倉, 料, 包裝) 聚合在庫 OnHand(Type=1/500)+Allocated(Type=2/500)。passthrough 到 DAL。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadPayloadOnhandRow>> GetTransloadPayloadOnhand(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs)
        {
            return this.TransloadReadRepository.GetTransloadPayloadOnhand(itemUIDs, warehouseUIDs);
        }

        /// <summary>GetInventory 狀態計算用：原收量(WorkOrder_Payload 收貨工單) 依 (倉,料,包裝) 聚合。passthrough 到 DAL。</summary>
        public IActionResult<IEnumerable<ITransloadReceivedRow>> GetTransloadReceivedByPackage(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs)
        {
            return this.TransloadReadRepository.GetTransloadReceivedByPackage(itemUIDs, warehouseUIDs);
        }

        /// <summary>
        /// 庫存異動歷程(供前端「出貨歷程」分頁)：**只顯收貨(1102100)/出貨(1102400)**，濾掉上架/移動(1102200)等。
        /// 注意：per-container 狀態(buildContainerStatus)直接走 repo 取全部 type，不受此顯示過濾影響。
        /// </summary>
        public IActionResult<IEnumerable<ITransloadPayloadHistoryRow>> GetPayloadHistory(Guid itemUID, Guid? warehouseUID, Guid? packageUID)
        {
            var rs = this.TransloadReadRepository.GetPayloadHistory(itemUID, warehouseUID, packageUID);
            if (rs != null && rs.Success && rs.Content != null)
            {
                rs.Content = rs.Content.Where(h => h.Type == 1102100 || h.Type == 1102400).ToList();
            }
            return rs;
        }

        /// <summary>
        /// GetInventory 狀態：依 (item,倉) 算「原收量 vs 目前在庫」，**兩者各自換算到最小單位件數後加總(分別計算)**，
        /// 再用 <see cref="DeriveStorageStatus"/> **合併**成 StorageStatus。回 dict：key="itemUID|warehouseUID"(小寫) → 狀態字串。
        /// 件數比可避開「拆包」(收 PALLET、在庫變 EACH)造成的 per-package 錯位。原收量範圍＝該 item+倉 所有未作廢收貨工單。
        /// 預留：by-package 原始資料來自 GetTransloadReceivedByPackage / GetTransloadPayloadOnhand，
        /// 日後 inventory detail 要顯示更細狀態時，可換 granularity 重用同一套 + 同一個 DeriveStorageStatus。
        /// </summary>
        public IActionResult<Dictionary<string, string>> GetTransloadStorageStatus(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs)
        {
            var rs = ActionResultTemplates.Result<Dictionary<string, string>>();
            try
            {
                var receivedPcs = new Dictionary<string, int>();
                var onhandPcs = new Dictionary<string, int>();
                const int BATCH = 1900;
                var ids = itemUIDs ?? new Guid[0];
                for (int off = 0; off < ids.Length; off += BATCH)
                {
                    var chunk = ids.Skip(off).Take(BATCH).ToArray();
                    // (分別計算 1) 原收量 by 包裝 → 換算件數累加到 item+倉
                    var recvRs = this.TransloadReadRepository.GetTransloadReceivedByPackage(chunk, warehouseUIDs);
                    if (recvRs != null && recvRs.Success && recvRs.Content != null)
                    {
                        foreach (var row in recvRs.Content)
                        {
                            var k = row.ItemUID.ToString().ToLower() + "|" + row.WarehouseUID.ToString().ToLower();
                            receivedPcs[k] = (receivedPcs.TryGetValue(k, out var v) ? v : 0) + ToPieces(row.PackageUID, row.ReceivedQty);
                        }
                    }
                    // (分別計算 2) 目前在庫(Type=1/500) by 包裝 → 換算件數累加到 item+倉
                    var onhandRs = this.TransloadReadRepository.GetTransloadPayloadOnhand(chunk, warehouseUIDs);
                    if (onhandRs != null && onhandRs.Success && onhandRs.Content != null)
                    {
                        foreach (var row in onhandRs.Content)
                        {
                            var k = row.ItemUID.ToString().ToLower() + "|" + row.WarehouseUID.ToString().ToLower();
                            onhandPcs[k] = (onhandPcs.TryGetValue(k, out var v) ? v : 0) + ToPieces(row.PackageUID, row.OnHandQty);
                        }
                    }
                }
                // (合併) 規則隔離在 DeriveStorageStatus
                var result = new Dictionary<string, string>();
                var keys = new HashSet<string>(receivedPcs.Keys);
                keys.UnionWith(onhandPcs.Keys);
                foreach (var k in keys)
                {
                    int recv = receivedPcs.TryGetValue(k, out var rv) ? rv : 0;
                    int onh = onhandPcs.TryGetValue(k, out var ov) ? ov : 0;
                    result[k] = DeriveStorageStatus(recv, onh);
                }
                rs.Content = result;
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Success = false;
                rs.Message = ex.Message;
            }
            return rs;
        }

        /// <summary>
        /// GetInventory 狀態(per package，與 detail 每櫃狀態同源)：
        /// ①TransactionLog 算每櫃狀態(item|ConNo)；②PayLoad 把每櫃對應到「目前在庫包裝」；
        /// ③每個 (item,倉,包裝) 列 = 其底下各櫃狀態彙總(任一非 IN_STORAGE → PARTIAL_OUT)。
        /// 回 dict key="itemUID|warehouseUID|packageUID"(小寫)→狀態。避開拆包錯位、且與 detail per-container 一致。
        /// </summary>
        public IActionResult<Dictionary<string, string>> GetTransloadStorageStatusByPackage(Guid[] itemUIDs, IEnumerable<Guid> warehouseUIDs)
        {
            var rs = ActionResultTemplates.Result<Dictionary<string, string>>();
            try
            {
                var received = new Dictionary<string, int>();   // item|con → 原收量件數
                var onhand = new Dictionary<string, int>();      // item|con → 淨在庫件數
                var pkgCons = new Dictionary<string, HashSet<string>>(); // item|wh|package → {item|con}
                const int BATCH = 1900;
                var ids = itemUIDs ?? new Guid[0];
                for (int off = 0; off < ids.Length; off += BATCH)
                {
                    var chunk = ids.Skip(off).Take(BATCH).ToArray();
                    var txRs = this.TransloadReadRepository.GetContainerTxSums(chunk, warehouseUIDs);
                    if (txRs != null && txRs.Success && txRs.Content != null)
                    {
                        foreach (var r in txRs.Content)
                        {
                            if (string.IsNullOrEmpty(r.ConNo)) continue;
                            var ck = r.ItemUID.ToString().ToLower() + "|" + r.ConNo.ToLower();
                            int pcs = ToPiecesSigned(r.PackageUID, r.Qty);
                            onhand[ck] = (onhand.TryGetValue(ck, out var o) ? o : 0) + pcs;
                            if (r.Type == 1102100) received[ck] = (received.TryGetValue(ck, out var rc) ? rc : 0) + pcs;
                        }
                    }
                    var ohRs = this.TransloadReadRepository.GetOnhandContainerPackages(chunk, warehouseUIDs);
                    if (ohRs != null && ohRs.Success && ohRs.Content != null)
                    {
                        foreach (var r in ohRs.Content)
                        {
                            if (string.IsNullOrEmpty(r.ConNo)) continue;
                            var pk = r.ItemUID.ToString().ToLower() + "|" + r.WarehouseUID.ToString().ToLower() + "|" + r.PackageUID.ToString().ToLower();
                            if (!pkgCons.TryGetValue(pk, out var set)) { set = new HashSet<string>(); pkgCons[pk] = set; }
                            set.Add(r.ItemUID.ToString().ToLower() + "|" + r.ConNo.ToLower());
                        }
                    }
                }
                // 每櫃狀態
                var conStatus = new Dictionary<string, string>();
                var conKeys = new HashSet<string>(received.Keys);
                conKeys.UnionWith(onhand.Keys);
                foreach (var k in conKeys)
                {
                    int recv = received.TryGetValue(k, out var rv) ? rv : 0;
                    int onh = onhand.TryGetValue(k, out var ov) ? ov : 0;
                    conStatus[k] = DeriveStorageStatus(recv, onh);
                }
                // 包裝列 = 其各櫃彙總(任一非 IN_STORAGE → PARTIAL_OUT)
                var result = new Dictionary<string, string>();
                foreach (var kv in pkgCons)
                {
                    bool anyOut = kv.Value.Any(c => (conStatus.TryGetValue(c, out var s) ? s : "IN_STORAGE") != "IN_STORAGE");
                    result[kv.Key] = anyOut ? "PARTIAL_OUT" : "IN_STORAGE";
                }
                rs.Content = result;
                rs.Success = true;
            }
            catch (Exception ex)
            {
                rs.Success = false;
                rs.Message = ex.Message;
            }
            return rs;
        }

        /// <summary>原生包裝單位數 → 最小單位件數(PackageCacheManager；已是最小層或換算失敗則回原值)。</summary>
        private int ToPieces(Guid packageUID, int qty)
        {
            try
            {
                var minPkg = this.PackageCacheManager.GetMinPackage(packageUID);
                if (minPkg != null && minPkg.UID != packageUID)
                {
                    var pcs = this.PackageCacheManager.GetReceivePackageUomQuantity(packageUID, minPkg.UID, qty);
                    if (pcs != null && pcs.Success) return pcs.Content;
                }
            }
            catch { /* 換算失敗保底用原值 */ }
            return qty;
        }

        /// <summary>
        /// 合併規則(隔離，定案只改這一處；之後 inventory detail 也共用)：原收量 vs 目前在庫(皆最小單位件數) → StorageStatus。
        /// onhand&lt;=0→FULLY_OUT；0&lt;onhand&lt;received→PARTIAL_OUT；onhand&gt;=received→IN_STORAGE。
        /// </summary>
        public static string DeriveStorageStatus(int receivedPcs, int onhandPcs)
        {
            if (onhandPcs <= 0) return "FULLY_OUT";
            if (onhandPcs < receivedPcs) return "PARTIAL_OUT";
            return "IN_STORAGE";
        }

        /// <summary>
        /// Transload 出貨單唯讀明細（供 Outbound 頁「檢視明細」）：該出貨實際揀出的 SKU/數量。DB 查詢在 DAL。
        /// 回 { RefNo, Items:[{ SKU, ItemName, Qty }] }。
        /// </summary>
        public IActionResult<dynamic> GetShipmentDetail(string refNo)
        {
            var rs = ActionResultTemplates.Result<dynamic>();
            if (string.IsNullOrEmpty(refNo))
            {
                rs.Success = false;
                rs.Message = LocMsg("COMMON_INCORRECT_PARAMETERS");
                return rs;
            }
            var rowsRs = this.TransloadReadRepository.GetShipmentDetailRows(refNo);
            if (!rowsRs.Success)
            {
                rs.Success = false;
                rs.Message = rowsRs.Message;
                return rs;
            }
            var items = (rowsRs.Content ?? Enumerable.Empty<ITransloadShipmentDetailRow>())
                .Select(r => new { SKU = r.SKU, ItemName = r.ItemName, Qty = r.Qty, AgingDays = r.AgingDays }).ToList();
            rs.Content = new { RefNo = refNo, Items = items };
            rs.Success = true;
            return rs;
        }

        /// <summary>
        /// Transload 出貨單列表(Outbound)：DB 查詢在 DAL；此處補客戶名(DrKnowAll)、組 ShipTo/ShipDate、對齊 Outbound 頁欄位。
        /// </summary>
        public IActionResult<dynamic> GetShipmentList(IEnumerable<Guid> customerUIDs, IEnumerable<Guid> warehouseUIDs)
        {
            var rs = ActionResultTemplates.Result<dynamic>();
            var rowsRs = this.TransloadReadRepository.GetShipmentListRows(customerUIDs, warehouseUIDs);
            if (!rowsRs.Success)
            {
                rs.Success = false;
                rs.Message = rowsRs.Message;
                return rs;
            }
            var data = (rowsRs.Content ?? Enumerable.Empty<ITransloadShipmentListRow>()).Select(b =>
            {
                var customer = b.PartyUID.HasValue ? DrKnowAll.GetCustomer(b.PartyUID.Value) : null;
                var shipDate = b.DeliveryDate ?? b.CreatedOn;
                var shipTo = string.Join(", ", new[] { b.Contact, b.ShipToCity, b.ShipToState }.Where(x => !string.IsNullOrEmpty(x)));
                return new
                {
                    VesselUID = b.UID,                 // 頁面 getRowId
                    BolUID = b.UID,
                    ManifestUID = b.ManifestUID,       // VoidOutbound 用
                    ShipOrderNo = b.ID ?? b.RefNo,
                    CustomerUID = b.PartyUID,
                    CustomerName = customer?.Name,
                    SourceCons = b.ManifestRefNo,      // ConNo
                    ShipMethod = (string)null,
                    ShipDate = shipDate.HasValue ? shipDate.Value.ToString("yyyy-MM-dd") : null,
                    Carrier = b.Carrier,
                    TrackingNumber = b.TrackingNumber,
                    ShipTo = shipTo,
                    WarehouseUID = b.WarehouseUID,
                    ShippedQty = b.ShippedQty,
                    UOM = string.IsNullOrEmpty(b.UOM) ? "Each" : b.UOM,
                    ShippedPallets = (int?)null,
                    ShippedDate = b.ShippedDate.HasValue ? b.ShippedDate.Value.ToString("yyyy-MM-dd") : null,
                    Status = b.Status ?? 0,
                    ManifestName = b.ManifestName,
                    ManifestNo = b.ManifestNo,
                    CreatedOn = b.CreatedOn.HasValue ? b.CreatedOn.Value.ToString("yyyy-MM-dd HH:mm") : null,
                    CreatedBy = b.CreatedBy,
                    ModifiedOn = b.ModifiedOn.HasValue ? b.ModifiedOn.Value.ToString("yyyy-MM-dd HH:mm") : null,
                    ModifiedBy = b.ModifiedBy,
                };
            }).ToList();
            rs.Content = data;
            rs.Success = true;
            return rs;
        }

        /// <summary>出貨完成(揀貨)用：該出貨單的 WorkOrder_Payload UID 清單（passthrough 到 DAL）。</summary>
        public IActionResult<IEnumerable<Guid>> GetOutboundPickPayloadUIDs(string refNo)
        {
            return this.TransloadReadRepository.GetOutboundPickPayloadUIDs(refNo);
        }

        /// <summary>依 RefNo + Type 取 manifest 狀態（passthrough 到 DAL）。</summary>
        public IActionResult<int> GetManifestStatusByRefNo(string refNo, int type)
        {
            return this.TransloadReadRepository.GetManifestStatusByRefNo(refNo, type);
        }
    }
}
