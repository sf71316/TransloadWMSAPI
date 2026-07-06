/* ============================================================================
   Transload 測試資料清除腳本（正式機 13.57.134.182 / WMS）
   用途：測試後刪除「測試建立的進貨/出貨單」整條鏈，含入庫已存入 onhand 的 PayLoad。
   安全設計：
     - 雙重條件：RefNo 規則 + 限定倉 = T2 Warhouse（避免誤刪他人資料）。
     - 先跑「預覽」區塊看清單與筆數，確認無誤再跑「刪除」區塊。
     - 交易包裹；子表先於父表刪除。
   不刪：主檔/租戶（Trucking2000 群組 / Party / Category / Warehouse / Schema 欄位 / 帳號）。
        如需連主檔一起清，見最底「(可選) 主檔/租戶 teardown」。
   ============================================================================ */

SET NOCOUNT ON;
SET XACT_ABORT ON;

------------------------------------------------------------------------------
-- 參數：改成你的測試單號規則（支援 LIKE 萬用字元 %）
------------------------------------------------------------------------------
DECLARE @RefNoPattern nvarchar(200) = N'Test-%';
DECLARE @WarehouseUID uniqueidentifier = '4598f8e2-4287-4841-b232-c4c710e4fbcf'; -- T2 Warhouse

------------------------------------------------------------------------------
-- 收集要刪除的 UID 集合（進、出貨單都含）
------------------------------------------------------------------------------
IF OBJECT_ID('tempdb..#m')     IS NOT NULL DROP TABLE #m;
IF OBJECT_ID('tempdb..#bol')   IS NOT NULL DROP TABLE #bol;
IF OBJECT_ID('tempdb..#ves')   IS NOT NULL DROP TABLE #ves;
IF OBJECT_ID('tempdb..#wo')    IS NOT NULL DROP TABLE #wo;
IF OBJECT_ID('tempdb..#wpl')   IS NOT NULL DROP TABLE #wpl;
IF OBJECT_ID('tempdb..#tk')    IS NOT NULL DROP TABLE #tk;
IF OBJECT_ID('tempdb..#ti')    IS NOT NULL DROP TABLE #ti;
IF OBJECT_ID('tempdb..#wopod') IS NOT NULL DROP TABLE #wopod;
IF OBJECT_ID('tempdb..#pl')    IS NOT NULL DROP TABLE #pl;
IF OBJECT_ID('tempdb..#pod')   IS NOT NULL DROP TABLE #pod;

SELECT UID INTO #m FROM WMS_Manifest
 WHERE RefNo LIKE @RefNoPattern AND WarehouseUID = @WarehouseUID;

SELECT UID INTO #bol FROM WMS_BOL          WHERE ManifestUID IN (SELECT UID FROM #m);
SELECT UID INTO #ves FROM WMS_Vessel       WHERE BolUID      IN (SELECT UID FROM #bol);
SELECT UID INTO #wo  FROM WMS_WorkOrder     WHERE ManifestUID IN (SELECT UID FROM #m);
SELECT UID INTO #wpl FROM WMS_WorkOrder_Payload WHERE WorkOrderUID IN (SELECT UID FROM #wo);
SELECT UID INTO #tk  FROM WMS_Ticket        WHERE WorkOrderUID IN (SELECT UID FROM #wo);
SELECT UID INTO #ti  FROM WMS_TicketInfo    WHERE TicketUID    IN (SELECT UID FROM #tk);
SELECT UID, PodUID INTO #wopod FROM WMS_WorkOrder_Pod WHERE WorkOrderUID IN (SELECT UID FROM #wo);

-- PayLoad：掛在 Vessel 上的根列 + 其血緣衍生列（onhand Type=2/10 也含）
;WITH pl_all AS (
    SELECT UID, OriginalPayloadUID FROM WMS_PayLoad WHERE VesselUID IN (SELECT UID FROM #ves)
    UNION ALL
    SELECT c.UID, c.OriginalPayloadUID
    FROM WMS_PayLoad c JOIN pl_all p ON c.OriginalPayloadUID = p.UID
)
SELECT DISTINCT UID INTO #pl FROM pl_all OPTION (MAXRECURSION 0);

-- Pod 集合（來自 payload.PODUID + WorkOrder_Pod.PodUID；排除空 GUID）
SELECT DISTINCT PodUID AS UID INTO #pod FROM (
    SELECT PODUID AS PodUID FROM WMS_PayLoad WHERE UID IN (SELECT UID FROM #pl)
    UNION
    SELECT PodUID FROM #wopod
) z
WHERE PodUID IS NOT NULL AND PodUID <> '00000000-0000-0000-0000-000000000000';

------------------------------------------------------------------------------
-- 【預覽】先看會刪什麼（確認後再執行下方刪除區塊）
------------------------------------------------------------------------------
SELECT ID, [Type], RefNo, [Status] FROM WMS_Manifest WHERE UID IN (SELECT UID FROM #m);
SELECT
   (SELECT COUNT(*) FROM #m)    AS Manifest,
   (SELECT COUNT(*) FROM #bol)  AS BOL,
   (SELECT COUNT(*) FROM #ves)  AS Vessel,
   (SELECT COUNT(*) FROM #pl)   AS PayLoad_含onhand,
   (SELECT COUNT(*) FROM #wo)   AS WorkOrder,
   (SELECT COUNT(*) FROM #wpl)  AS WO_Payload,
   (SELECT COUNT(*) FROM #wopod)AS WO_Pod,
   (SELECT COUNT(*) FROM #tk)   AS Ticket,
   (SELECT COUNT(*) FROM #ti)   AS TicketInfo,
   (SELECT COUNT(*) FROM #pod)  AS Pod;

------------------------------------------------------------------------------
-- 【刪除】確認預覽無誤後，反白以下到 COMMIT 一起執行
------------------------------------------------------------------------------
BEGIN TRAN;

DELETE FROM WMS_TicketInfo_Assignee_Relation     WHERE TicketInfoUID IN (SELECT UID FROM #ti);
DELETE FROM WMS_BulkPick_TicketInfoRelation       WHERE TicketInfoUID IN (SELECT UID FROM #ti);
DELETE FROM WMS_BulkPick_WorkOrderPayloadRelation WHERE OriginalWorkOrderPayloadUID IN (SELECT UID FROM #wpl)
                                                     OR BulkPickWorkOrderPayloadUID  IN (SELECT UID FROM #wpl);
DELETE FROM WMS_BulkPick        WHERE TicketUID IN (SELECT UID FROM #tk);
DELETE FROM WMS_TicketInfo      WHERE UID      IN (SELECT UID FROM #ti);
DELETE FROM WMS_TIcket_Relation WHERE TicketUID IN (SELECT UID FROM #tk) OR ParentUID IN (SELECT UID FROM #tk);
DELETE FROM WMS_Ticket          WHERE UID      IN (SELECT UID FROM #tk);
DELETE FROM WMS_WorkOrder_Pod   WHERE UID      IN (SELECT UID FROM #wopod);
DELETE FROM WMS_WorkOrder_Payload WHERE UID    IN (SELECT UID FROM #wpl);
DELETE FROM WMS_WorkOrder        WHERE UID     IN (SELECT UID FROM #wo);
DELETE FROM WMS_PayLoad          WHERE UID     IN (SELECT UID FROM #pl);   -- 含已入 onhand 的衍生列
DELETE FROM WMS_Pod              WHERE UID     IN (SELECT UID FROM #pod);
DELETE FROM WMS_Vessel_Manifest  WHERE VesselUID IN (SELECT UID FROM #ves);
DELETE FROM WMS_Vessel           WHERE UID     IN (SELECT UID FROM #ves);
DELETE FROM WMS_BOL              WHERE UID     IN (SELECT UID FROM #bol);
DELETE FROM WMS_Manifest         WHERE UID     IN (SELECT UID FROM #m);

COMMIT TRAN;
-- 清除後請重載 DrKnowAll(Redis) / 重啟 API，讓庫存快取同步。


/* ============================================================================
   (可選) 主檔 / 租戶 teardown — 僅在「連 Trucking2000 整套都不要」時才執行。
   一般測試只清交易資料，這段【保持註解】。帳號(YAEP_User)與其 GroupMembership
   由身分管理處理，這裡不動。
   ----------------------------------------------------------------------------
   DELETE FROM YAEP_Item_Category WHERE GroupUID = '9b4ad97d-2196-44e0-85c3-5f734d818350';
   DELETE FROM YAEP_Party_Type_Relation WHERE PartyUID IN
       (SELECT UID FROM YAEP_Party WHERE GroupUID = '9b4ad97d-2196-44e0-85c3-5f734d818350');
   DELETE FROM YAEP_Party    WHERE GroupUID = '9b4ad97d-2196-44e0-85c3-5f734d818350';
   DELETE FROM WMS_Warehouse WHERE UID = '4598f8e2-4287-4841-b232-c4c710e4fbcf';
   DELETE FROM YAEP_Group    WHERE UID = '2bb00716-83d5-4df1-9bc8-fa0d1a92a116'; -- T2 Warhouse group
   -- DELETE FROM YAEP_GroupMembership WHERE GroupUID='9b4ad97d-...';  -- 視需要(帳號關聯)
   DELETE FROM YAEP_Group    WHERE UID = '9b4ad97d-2196-44e0-85c3-5f734d818350'; -- Trucking2000
   ============================================================================ */
