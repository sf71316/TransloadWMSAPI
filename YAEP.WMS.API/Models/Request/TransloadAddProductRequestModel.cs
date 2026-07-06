using System;
using System.Collections.Generic;

namespace YAEP.WMS.API.Models.Request
{
    /// <summary>
    /// Transload 新增 SKU 請求：以最小輸入建立產品本體並自動建立包裝。
    /// </summary>
    public class TransloadAddProductRequestModel
    {
        /// <summary>產品代碼（= Item.ID），同時作為 Name。</summary>
        public string Sku { get; set; }

        /// <summary>客戶代碼（= Party.ID = T2 S_Client.ID）；內部解析成 CustomerUID 並寫入產品屬性。</summary>
        public string CustomerPartyName { get; set; }

        /// <summary>選填：自訂包裝結構（外→內排序，後端依序串 ParentUID）。null/空 → 建預設三層 PALLET/BOX/EACH。</summary>
        public List<TransloadPackageLevelModel> Packages { get; set; }
    }

    /// <summary>包裝層（供 AddProduct 自訂包裝結構）。外→內排序。</summary>
    public class TransloadPackageLevelModel
    {
        /// <summary>該層 UOM 的 UID（由 GetUomList 選）。</summary>
        public Guid UOM { get; set; }
        /// <summary>每 1 個上層單位含幾個本層單位（最外層 root 通常為 1）。</summary>
        public int Quantity { get; set; }
    }
}
