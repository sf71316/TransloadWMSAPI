/* ============================================================================
   新增 Transload 客戶 (YAEP_Party) — 比照 0218TX
   目標：正式機 13.57.134.182 / WMS。前置：Trucking2000(9b4ad97d) 群組已存在。
   說明：
     - 只需動兩張表：YAEP_Party + YAEP_Party_Type_Relation(掛 Customer 類型)。
     - @ID = 客戶代碼，會成為 ManifestID 的 {客戶代碼}（T2-{代碼}-IB/OB-...）。
     - 幂等：同群組同 ID 已存在則不重建；可重跑。
     - 欄位形狀完全比照 0218TX（Country/State/City/Zip 存單一空白、其餘字串存空字串）。
   執行後：重載 DrKnowAll(Redis)/重啟 API，客戶才會進快取、出現在前端下拉。
   ============================================================================ */

SET XACT_ABORT ON;

------------------------------------------------------------------------------
-- ★ 只改這三個值（多個客戶就複製整段、改值再跑）
------------------------------------------------------------------------------
DECLARE @ID          nvarchar(50)   = N'XXXXXX';                 -- 客戶代碼(= ManifestID 用)
DECLARE @Name        nvarchar(200)  = N'XXXXXX';                 -- 顯示名稱(0218TX 慣例 = 代碼)
DECLARE @Description nvarchar(500)  = N'客戶公司全名';            -- 公司全名(0218TX 放 COSCO SHIPPING Lines)

------------------------------------------------------------------------------
-- 固定值（Trucking2000 租戶 / Customer 類型 / 建立者）— 通常不用改
------------------------------------------------------------------------------
DECLARE @GroupUID     uniqueidentifier = '9b4ad97d-2196-44e0-85c3-5f734d818350'; -- Trucking2000
DECLARE @CustomerType uniqueidentifier = 'a9e7c28a-6ff9-45b4-a133-e38d8c7099b1'; -- Party_Type = Customer
DECLARE @By           varchar(50)      = 'admin';

BEGIN TRAN;

DECLARE @PartyUID uniqueidentifier;
SELECT @PartyUID = UID FROM YAEP_Party WHERE GroupUID = @GroupUID AND ID = @ID;

IF @PartyUID IS NULL
BEGIN
    SET @PartyUID = NEWID();
    INSERT INTO YAEP_Party
        (UID, GroupUID, ID, Name, Status, Description,
         Country, State, City, Zip, Address, Phone, PhoneExtension, Fax, Email,
         CreatedBy, CreatedOn, ModifiedBy, ModifiedOn)
    VALUES
        (@PartyUID, @GroupUID, @ID, @Name, 1, @Description,
         N' ', N' ', N' ', N' ', N'', N'', N'', N'', N'',
         @By, GETUTCDATE(), @By, GETUTCDATE());
END

IF NOT EXISTS (SELECT 1 FROM YAEP_Party_Type_Relation WHERE PartyUID = @PartyUID AND TypeUID = @CustomerType)
    INSERT INTO YAEP_Party_Type_Relation
        (PartyUID, TypeUID, Status, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn)
    VALUES
        (@PartyUID, @CustomerType, 1, @By, GETUTCDATE(), @By, GETUTCDATE());

COMMIT TRAN;

-- 結果
SELECT @PartyUID AS NewPartyUID, @ID AS CustomerCode, @Name AS CustomerName;


/* ============================================================================
   驗證關聯是否正確（新客戶 vs 參考樣本 0218TX 並排）
   逐項應為 OK：群組=Trucking2000、類型關聯存在且=Customer、狀態啟用。
   ============================================================================ */
SELECT
    p.ID                                   AS CustomerCode,
    p.Name                                 AS CustomerName,
    p.Status                               AS PartyStatus,
    g.ID                                   AS GroupID,            -- 應為 Trucking2000
    pt.ID                                  AS PartyType,          -- 應為 Customer
    r.Status                               AS RelationStatus,     -- 應為 1
    CASE WHEN g.UID = @GroupUID                      THEN 'OK' ELSE '✗群組錯' END  AS Chk_Group,
    CASE WHEN r.PartyUID IS NOT NULL                 THEN 'OK' ELSE '✗無類型關聯' END AS Chk_Relation,
    CASE WHEN pt.UID = @CustomerType                 THEN 'OK' ELSE '✗非Customer' END AS Chk_Customer,
    CASE WHEN p.Status = 1 AND ISNULL(r.Status,0) = 1 THEN 'OK' ELSE '✗狀態未啟用' END AS Chk_Status
FROM YAEP_Party p
LEFT JOIN YAEP_Group               g  ON g.UID  = p.GroupUID
LEFT JOIN YAEP_Party_Type_Relation r  ON r.PartyUID = p.UID
LEFT JOIN YAEP_Party_Type          pt ON pt.UID = r.TypeUID
WHERE p.UID = @PartyUID                                  -- 本次新增的客戶
   OR p.ID  = '0218TX'                                   -- 對照樣本
ORDER BY CASE WHEN p.UID = @PartyUID THEN 0 ELSE 1 END;

/* 進一步：模擬 GetCustomerList「依群組過濾、只回 Customer」，確認新客戶會被列出。
   應在結果中看到新客戶（代表前端下拉/AddProduct 解析得到）。 */
SELECT p.ID AS CustomerCode, p.Name, p.Status
FROM YAEP_Party p
JOIN YAEP_Party_Type_Relation r ON r.PartyUID = p.UID
JOIN YAEP_Party_Type          pt ON pt.UID = r.TypeUID AND pt.Name = 'Customer'
WHERE p.GroupUID = @GroupUID AND p.Status = 1
ORDER BY p.ID;
