# 模擬開發票測試：SIM2 案例表（2026-07-03）

環境：WMS API `192.168.1.19:8080`（staging DB 192.168.1.21/WMS）、T2 API `192.168.88.16:667`。
客戶 0412CA（KERRY APEX SFO）、倉 T2 Warhouse、DC 21 HDG。

**費率（21 HDG staging）**：Storage Fee＝free 10 天、day 11 起 $1/天/板；Storage Cost＝$0.05/天/板（全期，無 free days）。

**共同規則**：day N＝ArrivalDate＋(N−1)；free＝day 1~10；出貨當天 Onhand 已扣減（出貨日起不計該批）；ChargeThru＝7/3、無前次結算。

## 第 1 組：入出庫情境

| Case | Manifest# | Ref# | 條件設定 | Storage Fee 計算式 | Storage Cost 計算式 | 驗證結果 |
|---|---|---|---|---|---|---|
| 1-1 | T2-0412CA-IB-260000024 | IB-SIM2-Test-0703-1-1 | 6/3 收 10 板（IBITEM），未出貨 | 計費 6/13~7/3（day 11~31，21 天）：10板 × 21天 × $1 ＝ **$210** | 10板 × 31天 × $0.05 ＝ **$15.50** | ✅ PASS |
| 1-2 | T2-0412CA-IB-260000027 | IB-SIM2-Test-0703-1-2 | 6/13 收 20 板（IBITEM02），6/28 出 8（OB…1-2） | 計費 6/23~7/3：6/23~6/27 在庫 20（5 天）＋ 6/28~7/3 在庫 12（6 天）→ 20×5 ＋ 12×6 ＝ **$172** | (20×15天 ＋ 12×6天) × $0.05 ＝ 372 × 0.05 ＝ **$18.60** | ✅ PASS |
| 1-3 | T2-0412CA-IB-260000028 | IB-SIM2-Test-0703-1-3 | 6/13 收 5 板（IBITEM03），6/20 全出清（OB…1-3）；驗「出清未結仍列 Summary」 | 在倉只有 6/13~6/20（day 1~8）全在 free 內 → **$0** | 5板 × 7天（6/13~6/19；6/20 出清當天 Onhand=0）× $0.05 ＝ **$1.75** | ✅ PASS |
| 1-4 | T2-0412CA-IB-260000029 | IB-SIM2-Test-0703-1-4 | 6/28 收 6 板（SDG-0622），未出，仍在 free days 內 | 6/28~7/3 只有 day 1~6，全 free → **$0** | 6板 × 6天 × $0.05 ＝ **$1.80** | ✅ PASS |
| 1-5a | T2-0412CA-IB-260000030 | IB-SIM2-Test-0703-1-5a | 6/24 收 3 板（SDG-0622-2），今天恰為 **day 10**（free 最後一天，邊界） | 6/24~7/3＝day 1~10，恰好用完 free → **$0** | 3板 × 10天 × $0.05 ＝ **$1.50** | ✅ PASS |
| 1-5b | T2-0412CA-IB-260000031 | IB-SIM2-Test-0703-1-5b | 6/23 收 3 板（SDg-0626），今天恰為 **day 11**（計費第一天，邊界） | 6/23~7/3＝day 1~11，僅 day 11（7/3）計費 → 3板 × 1天 × $1 ＝ **$3** | 3板 × 11天 × $0.05 ＝ **$1.65** | ✅ PASS |
| 1-6 | T2-0412CA-IB-260000032 | IB-SIM2-Test-0703-1-6 | 7/3 收 3 板（IBITEM），**同日**全出清（OB…1-6）；驗當天進出 | 唯一一天 7/3 的 Onhand＝0（當天進出）→ **$0** | 0 × $0.05 ＝ **$0** | ✅ PASS |
| 1-7 | T2-0412CA-IB-260000033 | IB-SIM2-Test-0703-1-7 | 6/13 一單雙 SKU：IBITEM02×10＋SDG-0622×15，未出 | 各 SKU 獨立算，計費 day 11~21（11 天）：IBITEM02 10×11×$1＝**$110**；SDG-0622 15×11×$1＝**$165** | IBITEM02 10×21×0.05＝**$10.50**；SDG-0622 15×21×0.05＝**$15.75** | ✅ PASS |
| 1-8 | T2-0412CA-IB-260000034 | IB-SIM2-Test-0703-1-8 | 6/13 收 30 板（SDG-0622），分三批出清：6/25 出 10（OB…1-8a）、6/28 出 10（1-8b）、7/1 出 10（1-8c） | 計費 6/23 起：6/23~6/24 在庫 30（2 天）＋ 6/25~6/27 在庫 20（3 天）＋ 6/28~6/30 在庫 10（3 天）＋ 7/1 起 0 → 30×2 ＋ 20×3 ＋ 10×3 ＝ **$150** | (30×12天 ＋ 20×3天 ＋ 10×3天) × $0.05 ＝ 450 × 0.05 ＝ **$22.50** | ✅ PASS |

## 第 2 組：結算情境（UpsertSettlement／VoidSettlement）

| Case | 測試單 | 操作 | 預期／驗證 | 結果 |
|---|---|---|---|---|
| 2-1 | 1-1 | 第一段結算 6/3~6/20（SourceRef `SIM2-INV-A-0620`、$80、18 筆逐日明細）| 寫入成功、Onhand 快照=10、LastSettled=6/20 | ✅ PASS |
| 2-2 | 1-1 | 第二段結算 6/21~6/28（`SIM2-INV-B-0628`、$80、8 筆明細）| **多階段結算**：Settled[] 兩組並存（18＋8 筆）、各組尾筆 RunningAmt≡各自表頭 $80；**不變量 $80＋$80＋剩餘 This Charge $50 ≡ 全期 $210** | ✅ PASS |
| 2-3 | 1-5b | 結清到今天 7/3（`SIM2-INV-C-15B`、$3）| LastSettled=7/3、Prev Charged=$3、AgingDays=0；**仍有庫存故仍列 Summary**（在庫>0 恆列，明日起繼續計費）| ✅ PASS |
| 2-4 | 1-3 | 出清單結到出清日 6/20（`SIM2-INV-D-13`、$0）| 出清＋已結＝完全結清 → **從 Summary 消失**（回溯 ChargeThru≤6/19 可重現該單）| ✅ PASS |
| 2-5 | 1-1 | 回溯查詢 SettleDate=6/18（＜首段結算日 6/20）| 結算被過濾：LastSettled 空、Prev Charged 空、AgingDays=15（從 6/3）、在庫回算=10 | ✅ PASS |
| 2-6 | 1-1 | 同 vm＋SettledDate 原樣重打 A 段 | 幂等覆蓋：明細仍 18 筆不翻倍、Prev Charged 仍 $160 | ✅ PASS |
| 2-7 | 1-1 | Void `SIM2-INV-B-0628` 後再重寫 | Void 後 LastSettled 退回 6/20、Prev Charged 退回 $80、Settled[] 只剩 A 組；重寫後完整還原 $160 | ✅ PASS |
| 2-8 | 1-2 | 故意送超長 DayStatus 的結算（`SIM2-INV-X-BAD`）| 交易回滾：該筆 Success=false（truncated 錯誤），**表頭＋明細皆未落地**，1-2 維持未結算 | ✅ PASS |

## 第 3 組：查詢邊界／防呆

| Case | 情境 | 驗證 | 結果 |
|---|---|---|---|
| 3-1 | 回溯到收貨前（SettleDate=6/10）| SIM2 只列 6/3 收的 1-1（在庫回算 10、AgingDays 7、結算被過濾），其餘 8 張不列；1-1 Daily 恰 8 筆（6/3~6/10）| ✅ PASS |
| 3-2 | 無費率 DC（013 單，DC=22 HOU）| T2 storageFeeList 回 Success=true＋**空 dailyPrices**（freeDays=0）；前端 makeStepLookup 空清單回 null → Rate/day、Storage Cost 顯示「—」，**與 $0 區分**（漏建費率卡不會被誤當免費）| ✅ PASS |
| 3-3 | 缺櫃型/尺寸的列 | 暫時將 1-4 的 Vessel.ContainerType 清 NULL 實測：三個費用欄直接顯示「—」、不轉圈、不發 T2 請求（canFee 防呆）；測後已還原 | ✅ PASS |

## 第 0 組：回歸基準（T2-0412CA-IB-260000010，含既有 SIM-INV-20260615 結算）

- RateSum（day16~33）＝$18；This Charge（6/16~7/3）＝$795（45×15＋40×3）✅
- 不變量：已結 $225＋$795 ≡ 全期 $1,020；成本 $33.75＋$39.75 ≡ $73.50 ✅
- T2 storageFeeList 已照 endDate 截斷（回 33 筆，不再是 99999 天）；前端截止條件照約定保留 ✅

## 測試發現（非缺陷）

1. **T2「無費率」的回應行為已變**：由 1001 錯誤改為 Success=true＋空 dailyPrices。前端因空清單回 null 的設計不受影響；順手修正 FreeDays 欄在此情況也顯示「—」（原顯示 T2 給的 0，與 Rate/day 的「—」不一致）。
2. **「結清到今天」≠ 從清單消失**：仍有庫存的單恆列（明日起繼續計費）；只有「出清＋結到出清日」的完全結清單才不列。
3. 出貨 API 一律寫當下時間（`SetPayloadShipDate(..., DateTime.Now)`），無法由參數指定——測試的歷史出貨日全靠 SQL 回填 `WMS_PayLoad.ShipDate`。

## 附註

- 出貨單 Ref#：`OB-SIM2-Test-0703-1-2`（6/28 出 8）、`OB-SIM2-Test-0703-1-3`（6/20 出 5）、`OB-SIM2-Test-0703-1-6`（7/3 出 3）、`OB-SIM2-Test-0703-1-8a/b/c`（6/25、6/28、7/1 各出 10）。
- 歷史日期為測後回填：Vessel.ArrivalDate＋PayLoad.ReceivedDate 依 Case 回填、出貨 PayLoad.ShipDate 依上表回填（出貨 API 一律寫當下時間，無法由參數指定）。
- 第 0 組回歸（T2-0412CA-IB-260000010）：RateSum $18、This Charge $795、不變量 已結 $225 ＋ $795 ≡ 全期 $1,020；成本 $33.75 ＋ $39.75 ≡ $73.50，全數 PASS。
- 驗算方式：GetStorageDailyEvents 逐日 Onhand × T2 storageFeeList／storageCostList 逐日單價（稀疏階梯表展開）交乘加總，與手算式子比對。
