using General.Data.SQLConditionConverter.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using YAEP.Interfaces;
using YAEP.WMS.Constant.Enums;

namespace YAEP.WMS.Interfaces
{
    public interface IManifestRepository
    {
        IActionResult<IEnumerable<R>> GetManifestList<R>(IManifestSearchParameters Parameters) where R : class, IManifestListViewModel;
        /// <summary>
        /// Transload 入庫列表客製查詢：固定 Type=Inbound、Status&gt;0；一次 QueryMultiple 取回每 Manifest 一列的頭+彙總，
        /// 以及 carton 換算用的 (Manifest, PackageUID, 在倉Qty) 明細。彙總定義見 <see cref="ITransloadInboundRowViewModel"/>。
        /// </summary>
        /// <param name="customerUID">客戶 UID（選填）：過濾 Manifest.PartyUID。</param>
        /// <param name="status">ManifestStatus 細分（選填）：在 Status&gt;0 範圍內再過濾。</param>
        /// <param name="key">關鍵字（選填）：比對 Manifest.Name 或該 Manifest 任一 Vessel.RefNo。</param>
        IActionResult<ITransloadInboundListResult> GetTransloadInboundList(Guid? customerUID, int? status, string key);

        /// <summary>
        /// Transload 庫存列表（粒度 = 在庫 PayLoad，Type=Stock 1、Status=Active 500）。
        /// PayLoad→Vessel→BOL→Manifest，join YAEP_Item 取 SKU；客戶/Key 過濾在 SQL。
        /// OnHandPcs(最小單位件數) 不在此算，交 BLL 用 PackageCacheManager 換算。
        /// </summary>
        /// <param name="customerUID">客戶 UID（選填）：過濾 Manifest.PartyUID。</param>
        /// <param name="key">關鍵字（選填）：比對 SKU(Item.ID) 或 ConNo(Vessel.RefNo)。</param>
        IActionResult<IEnumerable<ITransloadInventoryRowViewModel>> GetTransloadInventoryList(Guid? customerUID, string key);

        IActionResult<bool> Delete(IManifestDeleteParameters Parameters);
        IActionResult<IManifestModel> GetInfo(Guid ManifestUID);
        IActionResult<bool> Add(IManifestModel Model);
        IActionResult<bool> Update(dynamic Model);
        IActionResult<bool> ChangeManifestStatus(Guid manifestUID, ManifestStatus status, string modifiedBy = "");
        IActionResult<IEnumerable<IManifestModel>> GetList(object condition);
        IActionResult<IManifestModel> GetData(object condition);
        IActionResult<IEnumerable<IManifestModel>> GetDataFromBOL(IEnumerable<Guid> bolUIDs);
        IActionResult<IEnumerable<ILocationMapping>> GetWarehouseMapping();
        IActionResult<IEnumerable<IManifestModel>> GetListBySQLConverter(IQueryConditionExtractor conditionExtractor);

    }
}
