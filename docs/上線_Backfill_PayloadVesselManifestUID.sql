/*
  Transload payload VesselManifestUID backfill
  ------------------------------------------------------------------
  目的：把配貨流程修正前(allocated payload 漏抄 VesselManifestUID)既有資料補回，
        讓 GetManifestOutboundRows(VM-bridge 版) 能查到部署前的歷史出貨。

  做法(兩段式，幂等、只填 NULL/Empty、絕不覆寫既有值)：
    Step1: stock(Type=1)  缺 VM <- 其入庫 WorkOrder_Payload 的 VesselManifestUID
    Step2: allocated(Type=2) 缺 VM <- 來源 stock(OriginalPayloadUID) 的 VesselManifestUID  (必須在 Step1 之後)

  範圍：@wh 指定倉(預設 T2 Warhouse)。只填 NULL/Empty，故不會動到「指出貨」的既有 VM(非 Transload)。
  staging(192.168.1.21) 實測覆蓋率 100%：stock 103/103、allocated 58/58、殘留 0。

  正式機執行前：
    1) 先備份 WMS_PayLoad(至少 UID, Type, VesselManifestUID, SlotUID, OriginalPayloadUID)。
    2) 確認 @wh 是該機 T2 倉 UID。
    3) 先以預設 dry-run(ROLLBACK)跑一次看 Step1/Step2 筆數與殘留=0。
    4) 確認無誤後，把結尾 ROLLBACK 改成 COMMIT 再跑一次。
  注意：以 sqlcmd -i 執行時請存成 ASCII/UTF-8，避免中文註解被 codepage 打亂(本檔註解全中文，建議用 SSMS 執行；或用隨附英文版)。
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @wh UNIQUEIDENTIFIER = '4598F8E2-4287-4841-B232-C4C710E4FBCF';  -- T2 Warhouse
DECLARE @E  UNIQUEIDENTIFIER = '00000000-0000-0000-0000-000000000000';

BEGIN TRAN;

-- Step 1: stock(Type=1) <- inbound WorkOrder_Payload VesselManifestUID
UPDATE WMS_PayLoad
SET VesselManifestUID = (
        SELECT TOP 1 wp.VesselManifestUID
        FROM WMS_WorkOrder_Payload wp
        JOIN WMS_WorkOrder wo ON wo.UID = wp.WorkOrderUID AND wo.Type = 1
        WHERE wp.PayloadUID = WMS_PayLoad.UID AND wp.VesselManifestUID IS NOT NULL AND wp.VesselManifestUID <> @E)
WHERE Type = 1
  AND (VesselManifestUID IS NULL OR VesselManifestUID = @E)
  AND SlotUID IN (SELECT UID FROM WMS_Slot WHERE WarehouseUID = @wh)
  AND EXISTS (SELECT 1 FROM WMS_WorkOrder_Payload wp
              JOIN WMS_WorkOrder wo ON wo.UID = wp.WorkOrderUID AND wo.Type = 1
              WHERE wp.PayloadUID = WMS_PayLoad.UID AND wp.VesselManifestUID IS NOT NULL AND wp.VesselManifestUID <> @E);
PRINT 'Step1 stock backfilled = ' + CAST(@@ROWCOUNT AS VARCHAR(10));

-- Step 2: allocated(Type=2) <- source stock (OriginalPayloadUID), run AFTER Step 1
UPDATE WMS_PayLoad
SET VesselManifestUID = (
        SELECT src.VesselManifestUID FROM WMS_PayLoad src WHERE src.UID = WMS_PayLoad.OriginalPayloadUID)
WHERE Type = 2
  AND (VesselManifestUID IS NULL OR VesselManifestUID = @E)
  AND SlotUID IN (SELECT UID FROM WMS_Slot WHERE WarehouseUID = @wh)
  AND OriginalPayloadUID IN (SELECT UID FROM WMS_PayLoad src
                             WHERE src.VesselManifestUID IS NOT NULL AND src.VesselManifestUID <> @E);
PRINT 'Step2 allocated backfilled = ' + CAST(@@ROWCOUNT AS VARCHAR(10));

-- Verify remaining (expect 0)
SELECT 'stock still missing' AS Chk, COUNT(*) AS N FROM WMS_PayLoad
WHERE Type=1 AND (VesselManifestUID IS NULL OR VesselManifestUID=@E)
  AND SlotUID IN (SELECT UID FROM WMS_Slot WHERE WarehouseUID=@wh)
UNION ALL
SELECT 'allocated still missing', COUNT(*) FROM WMS_PayLoad
WHERE Type=2 AND (VesselManifestUID IS NULL OR VesselManifestUID=@E)
  AND SlotUID IN (SELECT UID FROM WMS_Slot WHERE WarehouseUID=@wh);

ROLLBACK;   -- dry-run. 正式套用時改成 COMMIT。
PRINT '(dry-run rolled back; change ROLLBACK to COMMIT to apply)';
