/* ============================================================================
   Backfill：Transload stock payload 的 ReceivedDate 對齊 Vessel.ArrivalDate
   ----------------------------------------------------------------------------
   背景：計費/aging 起算日應為「實際入倉日(Vessel.ArrivalDate，使用者輸入)」。
        現階段收貨完成寫入的 ReceivedDate = 辦公室操作時間，可能晚於實際入倉。
        程式端(PayloadRepository.SetPayloadReceivedDate)已改為
        COALESCE(Vessel.ArrivalDate, 收貨完成時間)，本腳本補歷史資料。
   範圍：Type=1(Stock) 且有 VesselManifestUID(Transload 收貨鏈) 且 Vessel.ArrivalDate 有值。
        不限 Status(已出清的歷史列也對齊，出貨明細 dwell 用得到)。
   特性：幂等，可重複執行。ArrivalDate 為 NULL 者維持原 ReceivedDate 不動。
   注意：已結算的 vm 不受影響(aging 從最晚結算日起算)；
        未結算的 aging 會依新起算日變大(正確方向)。
   執行：staging(192.168.1.21/WMS) 先驗，再跑正式機。
   ============================================================================ */

-- ── Step 1. 預覽：會被更新的筆數與差異概況（先看這個） ──────────────────────
SELECT COUNT(*)                                        AS WillUpdateRows,
       SUM(CASE WHEN p.ReceivedDate IS NULL THEN 1 ELSE 0 END)                            AS NullReceivedDate,
       SUM(CASE WHEN CAST(p.ReceivedDate AS date) <> CAST(v.ArrivalDate AS date) THEN 1 ELSE 0 END) AS DateChanged,
       MIN(DATEDIFF(DAY, v.ArrivalDate, p.ReceivedDate)) AS MinShiftDays,
       MAX(DATEDIFF(DAY, v.ArrivalDate, p.ReceivedDate)) AS MaxShiftDays
FROM WMS_PayLoad p
JOIN WMS_Vessel v ON v.UID = p.VesselUID
WHERE p.Type = 1
  AND p.VesselManifestUID IS NOT NULL
  AND v.ArrivalDate IS NOT NULL
  AND (p.ReceivedDate IS NULL OR p.ReceivedDate <> v.ArrivalDate);

-- ── Step 2. 預覽明細（抽樣 50 筆核對） ─────────────────────────────────────
SELECT TOP 50 p.UID AS PayloadUID, p.ID, p.Status, p.Quantity,
       p.ReceivedDate AS OldReceivedDate, v.ArrivalDate AS NewReceivedDate,
       DATEDIFF(DAY, v.ArrivalDate, p.ReceivedDate) AS ShiftDays
FROM WMS_PayLoad p
JOIN WMS_Vessel v ON v.UID = p.VesselUID
WHERE p.Type = 1
  AND p.VesselManifestUID IS NOT NULL
  AND v.ArrivalDate IS NOT NULL
  AND (p.ReceivedDate IS NULL OR p.ReceivedDate <> v.ArrivalDate)
ORDER BY p.CreatedOn DESC;

-- ── Step 3. 執行更新（確認 Step1/2 沒問題後再跑） ──────────────────────────
BEGIN TRAN;

UPDATE p
SET p.ReceivedDate = v.ArrivalDate
FROM WMS_PayLoad p
JOIN WMS_Vessel v ON v.UID = p.VesselUID
WHERE p.Type = 1
  AND p.VesselManifestUID IS NOT NULL
  AND v.ArrivalDate IS NOT NULL
  AND (p.ReceivedDate IS NULL OR p.ReceivedDate <> v.ArrivalDate);

-- 印出實際更新筆數，應等於 Step 1 的 WillUpdateRows
SELECT @@ROWCOUNT AS UpdatedRows;

COMMIT TRAN;
-- 若筆數不符要回滾：把上行 COMMIT 改成 ROLLBACK TRAN;

-- ── Step 4. 驗證：不應再有可對齊而未對齊的列（預期 0） ─────────────────────
SELECT COUNT(*) AS RemainingMismatch
FROM WMS_PayLoad p
JOIN WMS_Vessel v ON v.UID = p.VesselUID
WHERE p.Type = 1
  AND p.VesselManifestUID IS NOT NULL
  AND v.ArrivalDate IS NOT NULL
  AND (p.ReceivedDate IS NULL OR p.ReceivedDate <> v.ArrivalDate);
