/* ============================================================================
   把使用者加入群組 (YAEP_GroupMembership) — 預設加入 Trucking2000
   目標：正式機 13.57.134.182 / WMS。前置：Trucking2000(9b4ad97d) 群組已存在、
        且 @UserUID 對應的 YAEP_User 帳號已存在。
   用途：GetCustomerList / AddProduct 依「登入者所屬群組」過濾；要讓某帳號能看到/
        操作 Trucking2000 的客戶，該帳號必須是本群組成員。
   幂等：已是成員則不重複加；可重跑。
   ============================================================================ */

SET XACT_ABORT ON;

------------------------------------------------------------------------------
-- ★ 改這個值（你要加入的使用者 UID）
------------------------------------------------------------------------------
DECLARE @UserUID  uniqueidentifier = '00000000-0000-0000-0000-000000000000'; -- ← 填 YAEP_User.UID

------------------------------------------------------------------------------
-- 固定值（Trucking2000 / 建立者）
------------------------------------------------------------------------------
DECLARE @GroupUID uniqueidentifier = '9b4ad97d-2196-44e0-85c3-5f734d818350'; -- Trucking2000
DECLARE @By       nvarchar(100)    = N'admin';

-- 防呆：帳號與群組都要存在才加
IF NOT EXISTS (SELECT 1 FROM YAEP_User  WHERE UID = @UserUID)
    THROW 50001, 'YAEP_User 不存在：請確認 @UserUID。', 1;
IF NOT EXISTS (SELECT 1 FROM YAEP_Group WHERE UID = @GroupUID)
    THROW 50002, 'YAEP_Group(Trucking2000) 不存在：請先建群組。', 1;

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM YAEP_GroupMembership WHERE GroupUID = @GroupUID AND UserUID = @UserUID)
    INSERT INTO YAEP_GroupMembership (GroupUID, UserUID, CreatedBy, CreatedOn)
    VALUES (@GroupUID, @UserUID, @By, GETUTCDATE());

COMMIT TRAN;


/* ============================================================================
   驗證關聯是否正確
   ============================================================================ */
-- ① 該使用者 ↔ 群組 關聯逐項檢查（應全 OK）
SELECT
    u.Account                                AS Account,
    u.Type                                   AS UserType,
    g.ID                                     AS GroupID,          -- 應為 Trucking2000
    gm.CreatedBy, gm.CreatedOn,
    CASE WHEN gm.UserUID IS NOT NULL THEN 'OK' ELSE '✗未加入' END AS Chk_Member,
    CASE WHEN g.UID = @GroupUID       THEN 'OK' ELSE '✗群組錯' END AS Chk_Group
FROM YAEP_User u
LEFT JOIN YAEP_GroupMembership gm ON gm.UserUID = u.UID AND gm.GroupUID = @GroupUID
LEFT JOIN YAEP_Group g            ON g.UID = gm.GroupUID
WHERE u.UID = @UserUID;

-- ② 列出 Trucking2000 目前所有成員（確認新成員已在內）
SELECT u.Account, u.Type, gm.CreatedBy, gm.CreatedOn
FROM YAEP_GroupMembership gm
JOIN YAEP_User u ON u.UID = gm.UserUID
WHERE gm.GroupUID = @GroupUID
ORDER BY u.Account;
