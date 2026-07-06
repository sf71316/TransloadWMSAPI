/* ================================================================
   T2 Item Category — 來源 staging 192.168.1.21/WMS → 正式機 13.57.134.182/WMS
   前置：Trucking2000(9b4ad97d) 需先存在。AddProduct 取該群組第一筆 category；
   功能上一筆即足夠(本檔含 staging 兩筆 T2/Transload，可自行刪一筆)。幂等可重跑。
   Item/Package/Category_Relation 不需預建(AddProduct 執行時產生)。
   ================================================================ */
SET XACT_ABORT ON;
BEGIN TRAN;

/* ---- YAEP_Item_Category (2 rows) ---- */
IF NOT EXISTS (SELECT 1 FROM YAEP_Item_Category WHERE UID='d1145667-b024-4138-9cff-e7171a808ed6')
    INSERT INTO YAEP_Item_Category ([UID], [GroupUID], [ID], [Name], [Status], [Type], [Description], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn]) VALUES ('d1145667-b024-4138-9cff-e7171a808ed6', '9b4ad97d-2196-44e0-85c3-5f734d818350', N'T2', N'T2', 1, 0, N'T2', N'CAPItemSyncer', '2026-05-29 00:00:00.000', N'CAPItemSyncer', '2026-05-29 00:00:00.000');
IF NOT EXISTS (SELECT 1 FROM YAEP_Item_Category WHERE UID='af626808-2cb9-4447-9162-fe673fefef31')
    INSERT INTO YAEP_Item_Category ([UID], [GroupUID], [ID], [Name], [Status], [Type], [Description], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn]) VALUES ('af626808-2cb9-4447-9162-fe673fefef31', '9b4ad97d-2196-44e0-85c3-5f734d818350', N'Transload', N'Transload', 1, 0, N'Transload', N'T2-InternalService', '2026-06-03 04:45:34.210', N'T2-InternalService', '2026-06-03 04:45:34.210');

COMMIT TRAN;
