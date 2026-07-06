/* ============================================================================
   Transload 功能上線 — 生產機 DB 部署腳本
   目標庫：13.57.134.182 / WMS（連線設定見 YAEP.WMS.API/Web.config.production）
   來源（已驗證）：staging 192.168.1.21 / WMS
   產生日期：2026-06-09

   說明：
   - 本腳本【幂等】，可重複執行；每段先檢查存在性才動作。
   - 經 staging↔生產機「全表全欄 + SP/FN/View」diff 後，列出 Transload 部署
     程式「實際會用到」而生產機缺少的物件。
   - 程式化物件（SP/函式/檢視）生產機其實比 staging 多，唯一缺的 Transload
     相依 SP 為 SP_GetSequenceAtomic，不需做整庫 SSDT 同步。
   - 所有新增欄位皆 NULL，對既有資料/流程無破壞。
   ============================================================================ */

SET XACT_ABORT ON;
BEGIN TRAN;

/* ---- 1) 原子取號 SP（ManifestID T2-{客戶}-{IB|OB}-{YY}{7碼} 併發安全）---- */
IF OBJECT_ID('dbo.SP_GetSequenceAtomic') IS NULL
EXEC('
CREATE PROCEDURE [dbo].[SP_GetSequenceAtomic]
    @belongtoUID varchar(100), @belongtoTag varchar(100), @User varchar(50)
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    DECLARE @Seq int;
    BEGIN TRAN;
        UPDATE WMS_Sequence WITH (UPDLOCK, SERIALIZABLE)
            SET @Seq = SequenceValue = SequenceValue + 1,
                ModifiedBy = @User, ModifiedOn = GETUTCDATE()
            WHERE BelongToUID = @belongtoUID AND BelongToTag = @belongtoTag;
        IF @@ROWCOUNT = 0
        BEGIN
            SET @Seq = 1;
            INSERT INTO WMS_Sequence (UID, BelongToUID, BelongToTag, SequenceValue,
                CreatedBy, CreatedOn, ModifiedBy, ModifiedOn)
            VALUES (NEWID(), @belongtoUID, @belongtoTag, @Seq, @User, GETUTCDATE(), @User, GETUTCDATE());
        END
    COMMIT TRAN;
    SELECT @Seq AS Seq;
END');

/* ---- 2) WMS_BOL：出貨追蹤碼 + 承運商 ---- */
IF COL_LENGTH('WMS_BOL','TrackingNumber') IS NULL
    ALTER TABLE WMS_BOL ADD TrackingNumber nvarchar(100) NULL;
IF COL_LENGTH('WMS_BOL','Carrier') IS NULL
    ALTER TABLE WMS_BOL ADD Carrier nvarchar(100) NULL;

/* ---- 3) WMS_Vessel：櫃層 Transload 屬性（FIFO 到倉日/裝櫃別/可堆疊/櫃尺寸/封條/重材積）---- */
IF COL_LENGTH('WMS_Vessel','SealNo')        IS NULL ALTER TABLE WMS_Vessel ADD SealNo        nvarchar(100)  NULL;
IF COL_LENGTH('WMS_Vessel','ContainerSize') IS NULL ALTER TABLE WMS_Vessel ADD ContainerSize int            NULL;
IF COL_LENGTH('WMS_Vessel','LoadingType')   IS NULL ALTER TABLE WMS_Vessel ADD LoadingType   int            NULL;
IF COL_LENGTH('WMS_Vessel','StackableType') IS NULL ALTER TABLE WMS_Vessel ADD StackableType int            NULL;
IF COL_LENGTH('WMS_Vessel','ArrivalDate')   IS NULL ALTER TABLE WMS_Vessel ADD ArrivalDate   datetime       NULL;
IF COL_LENGTH('WMS_Vessel','Weight')        IS NULL ALTER TABLE WMS_Vessel ADD Weight        decimal(18,4)  NULL;
IF COL_LENGTH('WMS_Vessel','Volume')        IS NULL ALTER TABLE WMS_Vessel ADD Volume        decimal(18,4)  NULL;

/* ---- 4) WMS_Vessel_Manifest：每筆 SKU 儲位數量/單位（per-SKU）---- */
IF COL_LENGTH('WMS_Vessel_Manifest','StorageQty') IS NULL
    ALTER TABLE WMS_Vessel_Manifest ADD StorageQty decimal(18,4) NULL;
IF COL_LENGTH('WMS_Vessel_Manifest','StorageUOM') IS NULL
    ALTER TABLE WMS_Vessel_Manifest ADD StorageUOM uniqueidentifier NULL;

/* ---- 5) WMS_PayLoad：到倉日（Transload 庫存 FIFO 以 COALESCE(ReceivedDate, Vessel.ArrivalDate, CreatedOn) 取最早）---- */
IF COL_LENGTH('WMS_PayLoad','ReceivedDate') IS NULL
    ALTER TABLE WMS_PayLoad ADD ReceivedDate datetime NULL;

COMMIT TRAN;

/* ============================================================================
   驗證（執行後應全部 = 1 / SP 存在）
   ============================================================================ */
SELECT
  CASE WHEN OBJECT_ID('dbo.SP_GetSequenceAtomic') IS NOT NULL THEN 1 ELSE 0 END AS SP_OK,
  CASE WHEN COL_LENGTH('WMS_BOL','TrackingNumber')        IS NOT NULL THEN 1 ELSE 0 END AS BOL_Tracking,
  CASE WHEN COL_LENGTH('WMS_BOL','Carrier')               IS NOT NULL THEN 1 ELSE 0 END AS BOL_Carrier,
  CASE WHEN COL_LENGTH('WMS_Vessel','SealNo')             IS NOT NULL THEN 1 ELSE 0 END AS V_SealNo,
  CASE WHEN COL_LENGTH('WMS_Vessel','ContainerSize')      IS NOT NULL THEN 1 ELSE 0 END AS V_ContainerSize,
  CASE WHEN COL_LENGTH('WMS_Vessel','LoadingType')        IS NOT NULL THEN 1 ELSE 0 END AS V_LoadingType,
  CASE WHEN COL_LENGTH('WMS_Vessel','StackableType')      IS NOT NULL THEN 1 ELSE 0 END AS V_StackableType,
  CASE WHEN COL_LENGTH('WMS_Vessel','ArrivalDate')        IS NOT NULL THEN 1 ELSE 0 END AS V_ArrivalDate,
  CASE WHEN COL_LENGTH('WMS_Vessel','Weight')             IS NOT NULL THEN 1 ELSE 0 END AS V_Weight,
  CASE WHEN COL_LENGTH('WMS_Vessel','Volume')             IS NOT NULL THEN 1 ELSE 0 END AS V_Volume,
  CASE WHEN COL_LENGTH('WMS_Vessel_Manifest','StorageQty')IS NOT NULL THEN 1 ELSE 0 END AS VM_StorageQty,
  CASE WHEN COL_LENGTH('WMS_Vessel_Manifest','StorageUOM')IS NOT NULL THEN 1 ELSE 0 END AS VM_StorageUOM,
  CASE WHEN COL_LENGTH('WMS_PayLoad','ReceivedDate')      IS NOT NULL THEN 1 ELSE 0 END AS PL_ReceivedDate;

/* ============================================================================
   附註：以下為 staging↔生產機 diff 發現、但【非 Transload 部署必要】的漂移，
         交由 WMS 核心 owner 決定是否補（本腳本不處理）：
   - WMS_PayLoad.PO / WMS_PayLoad.VendorID（未被本次部署程式參照）
   - WMS_WorkOrder_Payload.PO / WMS_WorkOrder_Payload.VendorID
   - WMS_Warehouse.Type（WarehouseRepository 走 SELECT *、Model 無 Type 屬性，缺欄不影響）
   - 整張表 WMS_TransactionType、YAEP_Package_Barcode（非 Transload，需 owner 確認用途）
   - staging 獨有的暫存/備份物件（temp / Test / *_bak / *_test / 兩個 View_CheckInventory*
     / spModifiyPayload 等）為開發殘留，生產機不需要。
   ============================================================================ */
