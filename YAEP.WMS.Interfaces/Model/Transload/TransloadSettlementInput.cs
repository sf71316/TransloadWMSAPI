using System;
using System.Collections.Generic;

namespace YAEP.WMS.Interfaces
{
    /// <summary>
    /// T2 回寫單筆結算（以 VesselManifestUID 為計費 key）。一張 VesselManifest 一週期結算一次，故同 vm 可多筆。
    /// OnhandAtSettle 由 WMS 於 upsert 當下計算(該 vm 現況在庫量)，不由 T2 帶；金額 SettledAmount 由 T2 帶(已結算 fee 來源)。
    /// </summary>
    public class TransloadSettlementInput
    {
        /// <summary>計費 key：對應 WMS_Vessel_Manifest.UID（必填）。</summary>
        public Guid VesselManifestUID { get; set; }
        /// <summary>本次結算日（必填；同 vm+SettledDate 視為同一筆，重打為更新→幂等）。</summary>
        public DateTime SettledDate { get; set; }
        /// <summary>本次計費期起（選填）。</summary>
        public DateTime? PeriodStart { get; set; }
        /// <summary>本次計費期迄（選填）。</summary>
        public DateTime? PeriodEnd { get; set; }
        /// <summary>本次結算天數。</summary>
        public int SettledDays { get; set; }
        /// <summary>T2 本次結算金額（已結算 StorageFee 顯示來源；WMS 不重算）。</summary>
        public decimal? SettledAmount { get; set; }
        /// <summary>T2 來源憑證號（invoice / order，選填）。</summary>
        public string SourceRef { get; set; }
        /// <summary>T2 發票 UID（正式關聯；與 SourceRef 並存，選填）。</summary>
        public Guid? InvoiceUID { get; set; }
        /// <summary>開票逐日明細快照（Daily Detail 的 This Charge 段；選填）。重打同一筆結算＝整批覆蓋。</summary>
        public List<TransloadSettlementDailyDetailInput> DailyDetails { get; set; }
    }

    /// <summary>
    /// 結算逐日明細（開票當下快照，欄位比照 Daily Detail 頁）。金額由 T2 計算帶入，WMS 只存不重算；
    /// Paid 段顯示以此為準（費率之後改版、庫存事件事後修正都不影響歷史）。
    /// </summary>
    public class TransloadSettlementDailyDetailInput
    {
        /// <summary>該日（date）。</summary>
        public DateTime Date { get; set; }
        /// <summary>該日狀態快照：Free / Charge。</summary>
        public string DayStatus { get; set; }
        /// <summary>該日在庫（包裝單位數）。</summary>
        public int Onhand { get; set; }
        public string UOM { get; set; }
        /// <summary>Rate/day（單位費率）。</summary>
        public decimal? Rate { get; set; }
        /// <summary>Daily Amt（= Rate × Onhand）。</summary>
        public decimal? Amount { get; set; }
        /// <summary>Cost/day（單位成本）。</summary>
        public decimal? Cost { get; set; }
        /// <summary>Daily Cost（= Cost × Onhand）。</summary>
        public decimal? CostAmount { get; set; }
        /// <summary>Running Amt（段內累計，開票快照）。</summary>
        public decimal? RunningAmount { get; set; }
        /// <summary>Running Cost（段內累計，開票快照）。</summary>
        public decimal? RunningCost { get; set; }
    }

    /// <summary>UpsertSettlement 端點請求：批次結算 + 操作者帳號(覆寫本請求 auth，記 CreatedBy/ModifiedBy)。</summary>
    public class TransloadUpsertSettlementRequest
    {
        /// <summary>操作者帳號（S2S 共用 token 無法識別實際操作者，由呼叫端帶）。</summary>
        public string CreatedBy { get; set; }
        /// <summary>本批結算項目。</summary>
        public List<TransloadSettlementInput> Settlements { get; set; }
    }

    /// <summary>VoidSettlement 端點請求：T2 刪/作廢發票時，依 SourceRef(發票 UID) 軟刪該發票的所有結算列。</summary>
    public class TransloadVoidSettlementRequest
    {
        /// <summary>操作者帳號。</summary>
        public string CreatedBy { get; set; }
        /// <summary>要作廢的 T2 發票識別號（建議用發票 UID；同一 SourceRef 的所有結算列一起 Status=0）。</summary>
        public string SourceRef { get; set; }
    }
}
