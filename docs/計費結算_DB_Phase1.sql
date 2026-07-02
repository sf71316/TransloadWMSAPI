-- ============================================================
-- 計費/結算 Phase 1 DB schema（idempotent，可重跑）
-- 目標：WMS（staging 192.168.1.21 / 上線時改正式機）
-- 內容：① WMS_PayLoad 加 VesselManifestUID + backfill + 索引
--       ② 新 table WMS_Vessel_Manifest_Settlement（結算歷程）
-- 2026-06-22
-- ============================================================

/* ① WMS_PayLoad 加 VesselManifestUID 欄 ------------------------------- */
IF COL_LENGTH('dbo.WMS_PayLoad', 'VesselManifestUID') IS NULL
    ALTER TABLE dbo.WMS_PayLoad ADD VesselManifestUID UNIQUEIDENTIFIER NULL;
GO

/* backfill-1：stock/一般 payload 從 WorkOrder_Payload 對回（vm UID 唯一一致） */
UPDATE pl
   SET pl.VesselManifestUID = x.VesselManifestUID
  FROM dbo.WMS_PayLoad pl
 CROSS APPLY (
       SELECT TOP 1 wp.VesselManifestUID
         FROM dbo.WMS_WorkOrder_Payload wp
        WHERE wp.PayloadUID = pl.UID
          AND wp.VesselManifestUID IS NOT NULL
        ORDER BY wp.CreatedOn          -- 取最早(收貨)那筆
 ) x
 WHERE pl.VesselManifestUID IS NULL;
GO

/* backfill-2：allocated(Type=2)/拆盤後 payload 由母單 OriginalPayloadUID 繼承
   多層鏈可重跑此段直到無可補 */
UPDATE c
   SET c.VesselManifestUID = p.VesselManifestUID
  FROM dbo.WMS_PayLoad c
  JOIN dbo.WMS_PayLoad p ON p.UID = c.OriginalPayloadUID
 WHERE c.VesselManifestUID IS NULL
   AND p.VesselManifestUID IS NOT NULL;
GO
UPDATE c
   SET c.VesselManifestUID = p.VesselManifestUID
  FROM dbo.WMS_PayLoad c
  JOIN dbo.WMS_PayLoad p ON p.UID = c.OriginalPayloadUID
 WHERE c.VesselManifestUID IS NULL
   AND p.VesselManifestUID IS NOT NULL;
GO

/* 索引：aging join、計費查詢用 VesselManifestUID */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_WMS_PayLoad_VesselManifestUID' AND object_id=OBJECT_ID('dbo.WMS_PayLoad'))
    CREATE NONCLUSTERED INDEX IX_WMS_PayLoad_VesselManifestUID
        ON dbo.WMS_PayLoad(VesselManifestUID) WITH (FILLFACTOR = 80);
GO

/* ② 新 table：結算歷程 ------------------------------------------------ */
IF OBJECT_ID('dbo.WMS_Vessel_Manifest_Settlement', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.WMS_Vessel_Manifest_Settlement (
        UID               UNIQUEIDENTIFIER CONSTRAINT DF_WMS_VM_Settlement_UID DEFAULT (newid()) NOT NULL,
        VesselManifestUID UNIQUEIDENTIFIER NOT NULL,        -- 計費 key
        PartyUID          UNIQUEIDENTIFIER NULL,            -- 客戶(denorm)
        WarehouseUID      UNIQUEIDENTIFIER NULL,            -- 倉(denorm)
        ItemUID           UNIQUEIDENTIFIER NULL,            -- SKU(denorm)
        SettledDate       DATETIME         NOT NULL,        -- 本次結算日
        PeriodStart       DATETIME         NULL,            -- 本次計費期起
        PeriodEnd         DATETIME         NULL,            -- 本次計費期迄
        SettledDays       INT              NOT NULL,        -- 本次結算天數
        OnhandAtSettle    INT              NULL,            -- 結算當下在庫量(WMS 算)
        SettledAmount     DECIMAL(18,4)    NULL,            -- T2 回寫金額(已結算 fee 來源)
        SourceRef         NVARCHAR(100)    NULL,            -- T2 invoice/order 號
        Status            INT              CONSTRAINT DF_WMS_VM_Settlement_Status DEFAULT (500) NOT NULL, -- 500有效/0作廢
        CreatedBy         VARCHAR(50)      NULL,
        CreatedOn         DATETIME         CONSTRAINT DF_WMS_VM_Settlement_CreatedOn DEFAULT (getutcdate()) NULL,
        ModifiedBy        VARCHAR(50)      NULL,
        ModifiedOn        DATETIME         CONSTRAINT DF_WMS_VM_Settlement_ModifiedOn DEFAULT (getutcdate()) NULL,
        CONSTRAINT PK_WMS_Vessel_Manifest_Settlement PRIMARY KEY CLUSTERED (UID ASC) WITH (FILLFACTOR = 80)
    );
    CREATE NONCLUSTERED INDEX IX_WMS_VM_Settlement_VesselManifestUID
        ON dbo.WMS_Vessel_Manifest_Settlement(VesselManifestUID ASC, Status DESC)
        INCLUDE(SettledDate, SettledDays, OnhandAtSettle, SettledAmount) WITH (FILLFACTOR = 80);
END
GO

/* 驗證 */
SELECT
    PayloadHasCol = COL_LENGTH('dbo.WMS_PayLoad','VesselManifestUID'),
    PayloadTotal  = (SELECT COUNT(*) FROM dbo.WMS_PayLoad),
    PayloadFilled = (SELECT COUNT(*) FROM dbo.WMS_PayLoad WHERE VesselManifestUID IS NOT NULL),
    PayloadNull   = (SELECT COUNT(*) FROM dbo.WMS_PayLoad WHERE VesselManifestUID IS NULL),
    SettlementTbl = OBJECT_ID('dbo.WMS_Vessel_Manifest_Settlement','U');
GO
