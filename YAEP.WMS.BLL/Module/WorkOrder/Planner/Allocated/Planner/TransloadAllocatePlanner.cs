using System;
using System.Collections.Generic;
using System.Linq;
using YAEP.WMS.BLL.Extension;
using YAEP.WMS.BLL.Model;
using YAEP.WMS.BLL.Model.Parameters;
using YAEP.WMS.Constant.Enums;
using YAEP.WMS.Interfaces;
using YAEP.WMS.Interfaces.Model;

namespace YAEP.WMS.BLL.Module
{
    /// <summary>
    /// Transload 出貨配貨 Planner（AllocateType.TransloadAllocate）。
    /// 與 FullAllocatedPlanner 唯一差異＝「來源候選的來源與排序」：
    ///   - 指定 SourcePayloadUID → 只從該 onhand Stock payload 扣，不足即 shortage(不溢到別櫃)。
    ///   - 未指定 → 該料 onhand 依 WMS_Vessel.ArrivalDate FIFO(舊先)依序扣。
    /// 其餘(暫存 onhand 預扣 ExecuteAllocated、配貨換算 ProcessAllocatedOnhand、產出 AllocatedPlannerResult、AllocateType=GeneralAllocate)
    /// 完全沿用 base，下游 agent/工單/ticket/扣庫存/回滾零改。
    /// 逐行處理(SourcePayloadUID 為 per-line)；同料多行以「共用可變候選清單」追蹤消耗(ProcessAllocatedOnhand 會就地遞減候選 Quantity)。
    /// </summary>
    internal class TransloadAllocatePlanner : AbstractAllocatePlanner
    {
        private readonly ITransloadReadRepository _transloadReadRepo;

        public TransloadAllocatePlanner(AllocatedPlannerInitParameters allocatedPlannerInitParameters)
          : base(allocatedPlannerInitParameters)
        {
            _transloadReadRepo = allocatedPlannerInitParameters.TransloadReadRepository;
        }

        public override IEnumerable<AllocatedPlannerResult> PlanByWMS(
            IEnumerable<AllocatedPlannerInnerParameter> parameters, bool passPackageVersion, bool isChinaWarehouse)
        {
            throw new NotImplementedException();
        }

        public override IEnumerable<AllocatedPlannerResult> ExternalOrderPlanByWMS(Guid warehouseUID,
            IEnumerable<IVesselManifestModel> parameters, bool passPackageVersion, bool isChinaWarehouse)
        {
            var result = new List<AllocatedPlannerResult>();
            if (_transloadReadRepo == null)
            {
                this._tracingAgent.Trace("TransloadAllocatePlanner: TransloadReadRepository is null");
                return result;
            }
            try
            {
                var lines = parameters.ToList();
                // 各料被「指定」的 payload 集合 → FIFO 候選需排除這些，避免同料指定行與 FIFO 行重複扣同一 payload。
                var specifiedByItem = lines
                    .Where(l => l.SourcePayloadUID.HasValue && l.SourcePayloadUID.Value != Guid.Empty)
                    .GroupBy(l => l.ItemUID)
                    .ToDictionary(g => g.Key, g => new HashSet<Guid>(g.Select(l => l.SourcePayloadUID.Value)));

                // 共用可變候選快取：FIFO 以 itemUID 為 key、指定以 payloadUID 為 key。ProcessAllocatedOnhand 會就地遞減 Quantity。
                var fifoCache = new Dictionary<Guid, List<ILocationItemViewModel>>();
                var specifiedCache = new Dictionary<Guid, List<ILocationItemViewModel>>();

                foreach (var item in lines)
                {
                    var e = new AllocatedPlannerResult
                    {
                        ItemUID = item.ItemUID,
                        VesselManifestUID = item.UID,
                        VesselUID = item.VesselUID,
                        // per-line：此結果只對應這一筆 vitem。短缺 Response(ExternalOutbound...Agent.cs:107) 會用
                        // VesselManifestCollection.Any(x=>x.UID==p.VesselManifestUID) 回查 request，故必設(否則 null → NRE)。
                        VesselManifestCollection = new List<IVesselManifestModel> { item },
                    };

                    bool specified = item.SourcePayloadUID.HasValue && item.SourcePayloadUID.Value != Guid.Empty;
                    List<ILocationItemViewModel> candidates;
                    if (specified)
                    {
                        if (!specifiedCache.TryGetValue(item.SourcePayloadUID.Value, out candidates))
                        {
                            candidates = LoadCandidates(warehouseUID, item.ItemUID, item.SourcePayloadUID, item.OnhandType, null);
                            specifiedCache[item.SourcePayloadUID.Value] = candidates;
                        }
                    }
                    else
                    {
                        if (!fifoCache.TryGetValue(item.ItemUID, out candidates))
                        {
                            specifiedByItem.TryGetValue(item.ItemUID, out var excl);
                            candidates = LoadCandidates(warehouseUID, item.ItemUID, null, item.OnhandType, excl);
                            fifoCache[item.ItemUID] = candidates;
                        }
                    }

                    // Phase A：以候選(FIFO/指定)算要扣的真實 payload，並預扣成暫存 onhand 副本。
                    var allocatedReal = new List<AllocatedItem>();
                    int onhandA = 0;
                    bool okA = this.ProcessAllocatedOnhand(item, candidates, passPackageVersion, ref allocatedReal, ref onhandA);
                    if (!okA)
                    {
                        e.IsComplete = false;
                        e.Onhand = onhandA;
                        e.ShortageQty = onhandA - item.Qty;
                        result.Add(e);
                        continue;
                    }

                    // ⚠ base 的 IVesselManifestModel ProcessAllocatedOnhand 在「部分填滿(跨 payload)」else 分支(AbstractAllocatePlanner.cs:238)
                    // 只設 PayloadUID/AllocatedQty、未設 AllocatedPackageUID(留 Guid.Empty)，會讓 ExecuteAllocated 走「包裝不同」分支並
                    // GetPackage(Guid.Empty)=null → line 122 NRE「alpkg 取不到包裝」。補成＝來源 payload 的包裝(AllocatedQty 即以該包裝計)。
                    foreach (var a in allocatedReal)
                    {
                        if (a.AllocatedPackageUID == Guid.Empty)
                        {
                            var src = candidates.FirstOrDefault(c => c.UID == a.PayloadUID);
                            if (src != null) a.AllocatedPackageUID = src.OriginalPackageUID;
                        }
                    }

                    var temp = this._AllocatedExecutor.ExecuteAllocated(allocatedReal);
                    if (temp == null || !temp.Success || temp.Content == null)
                    {
                        this._tracingAgent.Trace($"TransloadAllocatePlanner: reserve temporary onhand failed: {temp?.Message}");
                        e.IsComplete = false;
                        e.Onhand = onhandA;
                        e.ShortageQty = 0;
                        result.Add(e);
                        continue;
                    }

                    // Phase B：對暫存副本配貨 → e.Items 指向副本(下游工單/扣庫存用)；OnhandPayloadItems 供 agent/executor 驗量與 Clear/Recovery。
                    // ⚠ ProcessAllocatedOnhand 會「就地遞減」候選 Quantity，故 OnhandPayloadItems 必須用「未遞減的 Clone 副本」(與 base FullAllocatedPlanner
                    // 的 temporaryPayloadlistClone 同作法)。否則下游 FullAllocatedExecutor 的 `item.Qty <= _pl.Quantity` 會因 Quantity 已歸 0 而失敗 →
                    // 工單回 null Content → ExternalOutbound...Agent line 253 `p.Workorder` NRE。
                    var tempWork = temp.Content.Where(p => p.ItemUID == item.ItemUID).ToList();
                    var tempFull = tempWork.Clone<List<ILocationItemViewModel>>();   // 保留原量，供 OnhandPayloadItems
                    var allocatedTemp = new List<AllocatedItem>();
                    int onhandB = 0;
                    bool okB = this.ProcessAllocatedOnhand(item, tempWork, passPackageVersion, ref allocatedTemp, ref onhandB);
                    if (!okB)
                    {
                        // 預扣成功卻配不出(理論上不會)；標記未完成讓 agent 回滾整筆 tran。
                        this._tracingAgent.Trace("TransloadAllocatePlanner: allocate from temporary onhand failed after reserve");
                        e.IsComplete = false;
                        e.Onhand = onhandB;
                        e.ShortageQty = onhandB - item.Qty;
                        e.OnhandPayloadItems.AddRange(tempFull);
                        result.Add(e);
                        continue;
                    }

                    e.Items = allocatedTemp;
                    e.OnhandPayloadItems.AddRange(tempFull.Where(p => allocatedTemp.Any(x => x.PayloadUID == p.PayloadUID)));
                    e.IsComplete = true;
                    result.Add(e);
                }
            }
            catch (Exception ex)
            {
                this._tracingAgent.Trace($"TransloadAllocatePlanner exception {ex.Message}", ex);
                return new List<AllocatedPlannerResult>();
            }
            return result;
        }

        /// <summary>
        /// 由 DAL 取可配 onhand Stock payload，轉成 ILocationItemViewModel 候選。
        /// Sequence 設成 FIFO 名次(base ProcessAllocatedOnhand 以 OrderBy(Sequence) 取用)；exclude 為要排除的 payload(指定行已佔)。
        /// </summary>
        private List<ILocationItemViewModel> LoadCandidates(Guid warehouseUID, Guid itemUID, Guid? sourcePayloadUID, int onhandType, HashSet<Guid> exclude)
        {
            var rows = this._transloadReadRepo.GetAllocatableStockPayloads(warehouseUID, itemUID, sourcePayloadUID);
            var list = new List<ILocationItemViewModel>();
            if (rows == null || !rows.Success || rows.Content == null)
            {
                return list;
            }
            int rank = 0;
            foreach (var r in rows.Content)
            {
                if (exclude != null && exclude.Contains(r.PayloadUID))
                {
                    continue;
                }
                rank++;
                // ⚠ 正規化到 min(Each) 單位：base AbstractAllocatePlanner 一般流程(line 88-92)會先把候選
                //    Quantity 換算成 min 包裝層再配貨；本 planner 自走 foreach 繞過了它。Transload onhand payload
                //    以「收貨包裝層(如 Box)」存(Quantity=箱數)，若不換算，ProcessAllocatedOnhand 逐筆配貨迴圈會用
                //    「要求量(min/件) <= onhandPayload.Quantity(Box 箱數)」比錯單位 → 假缺貨。換成 min 後全程同單位；
                //    下游 ExecuteAllocated 的「不同包裝層」分支再對真實 Box payload 換算扣帳。
                var minPkg = this._PackageMappingCache.GetMinPackage(r.OriginalPackageUID);
                var minQty = this._PackageMappingCache
                    .GetReceivePackageUomQuantity(r.OriginalPackageUID, minPkg.UID, r.Quantity).Content;
                list.Add(new LocationItemInnerViewModel
                {
                    UID = r.PayloadUID,
                    PayloadUID = r.PayloadUID,
                    ItemUID = r.ItemUID,
                    Quantity = minQty,
                    OriginalPackageUID = minPkg.UID,
                    PackageUID = minPkg.UID,
                    SlotUID = r.SlotUID,
                    VesselUID = r.VesselUID ?? Guid.Empty,
                    Type = onhandType,
                    Sequence = rank,                 // FIFO 名次(DAL 已依 ArrivalDate 排序)
                    PackageSerialNumber = rank,
                });
            }
            return list;
        }
    }
}
