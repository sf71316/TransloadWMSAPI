/* ============================================================================
   Transload — WMS_Vessel.ContainerSize int → uniqueidentifier(Guid) + 新增 ContainerType
   來源決策：
     - ContainerSize 改存 T2 rate-cards/lookups 的 ContainerSizes.UID(Guid)。
     - 既有非 null 值(staging: 3/4/20/30/40，共135筆)一律 backfill 成 40' Guid
       7B428522-E774-4849-99B8-2DF2111844F7（使用者定案：非 null 一律 40'）。
     - 新增 ContainerType uniqueidentifier NULL（對應 lookups.ContainerTypes.UID；供 Inventory
       tab 抓 T2 費用用，先不顯示）。
   產生日期：2026-06-23
   說明：
     - 本腳本【冪等】，可重複執行。ContainerSize 若已是 uniqueidentifier 則自動略過轉換。
     - ContainerSize 無預設約束、不在任何索引(IX_Vessel_Common/GetManifestStatus/Onhand 均不含)，
       故 drop/rename 安全。
     - 先在 staging(192.168.1.21/WMS) 驗證，再上生產機(13.57.134.182/WMS)。
   ============================================================================ */

SET XACT_ABORT ON;
BEGIN TRAN;

/* ---- 1) 新增 ContainerType（Guid，NULL）---- */
IF COL_LENGTH('WMS_Vessel','ContainerType') IS NULL
    ALTER TABLE WMS_Vessel ADD ContainerType uniqueidentifier NULL;

/* ---- 2) ContainerSize 轉型 ----
   2a) 欄位不存在 → 直接建 uniqueidentifier。
   2b) 已是 int → 加暫存 Guid 欄 → backfill(非 null→40') → drop int → rename。
   2c) 已是 uniqueidentifier → 略過。 */
IF COL_LENGTH('WMS_Vessel','ContainerSize') IS NULL
BEGIN
    ALTER TABLE WMS_Vessel ADD ContainerSize uniqueidentifier NULL;
END
ELSE IF EXISTS (SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id
                WHERE c.object_id = OBJECT_ID('WMS_Vessel') AND c.name = 'ContainerSize' AND t.name = 'int')
BEGIN
    IF COL_LENGTH('WMS_Vessel','ContainerSizeGuid') IS NULL
        EXEC('ALTER TABLE WMS_Vessel ADD ContainerSizeGuid uniqueidentifier NULL');
    -- backfill：每筆非 null int → 40' Guid
    EXEC('UPDATE WMS_Vessel SET ContainerSizeGuid = ''7B428522-E774-4849-99B8-2DF2111844F7'' WHERE ContainerSize IS NOT NULL');
    -- drop 舊 int 欄 → rename 暫存欄為 ContainerSize
    EXEC('ALTER TABLE WMS_Vessel DROP COLUMN ContainerSize');
    EXEC sp_rename 'WMS_Vessel.ContainerSizeGuid', 'ContainerSize', 'COLUMN';
END

COMMIT TRAN;

/* ---- 驗證 ---- */
SELECT t.name AS ContainerSize_Type, c.is_nullable
FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id
WHERE c.object_id = OBJECT_ID('WMS_Vessel') AND c.name = 'ContainerSize';

SELECT CASE WHEN COL_LENGTH('WMS_Vessel','ContainerType') IS NULL
            THEN 'NO ContainerType' ELSE 'HAS ContainerType' END AS ContainerType_Col;

SELECT ContainerSize, COUNT(*) AS Cnt FROM WMS_Vessel GROUP BY ContainerSize ORDER BY Cnt DESC;
