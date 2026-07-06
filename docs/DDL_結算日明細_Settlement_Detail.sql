/* ============================================================================
   Transload 結算日明細（T2 開票逐日快照）DDL — 幂等，可重複執行
   ----------------------------------------------------------------------------
   背景：Daily Detail 的 Paid 段改以「結算當下存檔的逐日明細」為準（不再用現行
        費率重算，歷史不漂移）。T2 開票時經 UpsertSettlement 帶 DailyDetails 寫入。
   內容：1) 表頭 WMS_Vessel_Manifest_Settlement 加欄 InvoiceUID（與 SourceRef 並存）
        2) 新表 WMS_Vessel_Manifest_Settlement_Detail（每日一列；六個金額欄全存）
   執行：staging(192.168.1.21/WMS)【已於 2026-07-02 執行】 → 正式機(部署時)。
   注意：sqlcmd 執行要帶 -f 65001（本檔為 UTF-8，否則中文註解亂碼會弄壞語法）；SSMS 開檔直接執行不受影響。
   ============================================================================ */

-- 1) 表頭加 InvoiceUID（T2 發票 UID；與 SourceRef 並存：InvoiceUID=正式關聯、SourceRef=顯示/Void key）
IF NOT EXISTS (SELECT 1 FROM sys.columns
               WHERE object_id = OBJECT_ID('dbo.WMS_Vessel_Manifest_Settlement') AND name = 'InvoiceUID')
BEGIN
    ALTER TABLE dbo.WMS_Vessel_Manifest_Settlement ADD InvoiceUID UNIQUEIDENTIFIER NULL;
END;
GO

-- 2) 結算日明細表（grain = 結算表頭 × 日；欄位比照 Daily Detail 頁面 + 金額六欄）
IF OBJECT_ID('dbo.WMS_Vessel_Manifest_Settlement_Detail', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.WMS_Vessel_Manifest_Settlement_Detail (
        UID               UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_WMS_VMSettleDetail_UID DEFAULT (NEWID()),
        SettlementUID     UNIQUEIDENTIFIER NOT NULL,   -- FK → WMS_Vessel_Manifest_Settlement.UID
        VesselManifestUID UNIQUEIDENTIFIER NOT NULL,   -- denorm(計費 key)，查詢免 join 表頭
        [Date]            DATE             NOT NULL,   -- 該日
        DayStatus         VARCHAR(10)      NULL,       -- Free / Charge（開票當下的判定快照）
        Onhand            INT              NOT NULL,   -- 該日在庫(包裝單位數)
        UOM               NVARCHAR(100)    NULL,
        Rate              DECIMAL(18, 4)   NULL,       -- Rate/day(單位費率)
        Amount            DECIMAL(18, 4)   NULL,       -- Daily Amt = Rate × Onhand
        Cost              DECIMAL(18, 4)   NULL,       -- Cost/day(單位成本)
        CostAmount        DECIMAL(18, 4)   NULL,       -- Daily Cost = Cost × Onhand
        RunningAmount     DECIMAL(18, 4)   NULL,       -- Running Amt(段內累計，開票快照)
        RunningCost       DECIMAL(18, 4)   NULL,       -- Running Cost(段內累計，開票快照)
        Status            INT              NOT NULL CONSTRAINT DF_WMS_VMSettleDetail_Status DEFAULT (500),
        CreatedBy         VARCHAR(50)      NULL,
        CreatedOn         DATETIME         NULL CONSTRAINT DF_WMS_VMSettleDetail_CreatedOn DEFAULT (GETUTCDATE()),
        ModifiedBy        VARCHAR(50)      NULL,
        ModifiedOn        DATETIME         NULL CONSTRAINT DF_WMS_VMSettleDetail_ModifiedOn DEFAULT (GETUTCDATE()),
        CONSTRAINT PK_WMS_Vessel_Manifest_Settlement_Detail PRIMARY KEY CLUSTERED (UID),
        CONSTRAINT FK_WMS_VMSettleDetail_Settlement FOREIGN KEY (SettlementUID)
            REFERENCES dbo.WMS_Vessel_Manifest_Settlement (UID)
    );
    -- 讀取路徑：依表頭抓整批明細（幂等重打時整批 delete）/ 依 vm+日期範圍列 Paid 段
    CREATE NONCLUSTERED INDEX IX_WMS_VMSettleDetail_Settlement
        ON dbo.WMS_Vessel_Manifest_Settlement_Detail (SettlementUID);
    CREATE NONCLUSTERED INDEX IX_WMS_VMSettleDetail_Vm_Date
        ON dbo.WMS_Vessel_Manifest_Settlement_Detail (VesselManifestUID, [Date]);
END;
GO

-- 3) 驗證
SELECT (SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.WMS_Vessel_Manifest_Settlement') AND name = 'InvoiceUID') AS HasInvoiceUID,
       (SELECT COUNT(*) FROM sys.tables  WHERE name = 'WMS_Vessel_Manifest_Settlement_Detail') AS HasDetailTable;
