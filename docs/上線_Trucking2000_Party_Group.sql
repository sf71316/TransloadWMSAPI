/* ================================================================
   T2 租戶 Trucking2000 — Party / Group 資料 (來源 staging 192.168.1.21/WMS)
   目標：正式機 13.57.134.182/WMS。帳號(YAEP_User)不在此腳本範圍。
   前置：CAP(f5e679e8)、Customer型(a9e7c28a)、Role(8ac1d887) 正式機已存在。
   幂等：每筆 IF NOT EXISTS 守衛，可重跑。
   ================================================================ */
SET XACT_ABORT ON;
BEGIN TRAN;

/* ---- YAEP_Group (1 rows) ---- */
IF NOT EXISTS (SELECT 1 FROM YAEP_Group WHERE UID='9b4ad97d-2196-44e0-85c3-5f734d818350')
    INSERT INTO YAEP_Group ([UID], [ID], [ParentUID], [Name], [Description], [Abbrev], [Type], [Status], [Sort], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn], [DefaultRoleUID]) VALUES ('9b4ad97d-2196-44e0-85c3-5f734d818350', N'Trucking2000', 'f5e679e8-5bee-49dd-8f05-2f4539e640af', N'Trucking2000', NULL, N'', 200, 1, 0, N'Tester', '2019-07-25 03:54:28.727', N'Tester', '2019-07-25 03:54:28.727', '8ac1d887-0ffc-4ae3-8c62-a61384074ea7');

/* ---- YAEP_Party (1 rows) ---- */
IF NOT EXISTS (SELECT 1 FROM YAEP_Party WHERE UID='1959665e-b004-4118-8b82-9f81eca03582')
    INSERT INTO YAEP_Party ([UID], [GroupUID], [ID], [Name], [Status], [Description], [Country], [State], [City], [Zip], [Address], [Phone], [PhoneExtension], [Fax], [Email], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn]) VALUES ('1959665e-b004-4118-8b82-9f81eca03582', '9b4ad97d-2196-44e0-85c3-5f734d818350', N'0218TX', N'0218TX', 1, N'COSCO SHIPPING Lines', N' ', N' ', N' ', N' ', N'', N'', N'', N'', N'', N' ', '2023-08-17 07:53:30.480', N'tonym', '2023-11-06 08:35:31.150');

/* ---- YAEP_Party_Type_Relation (1 rows) ---- */
IF NOT EXISTS (SELECT 1 FROM YAEP_Party_Type_Relation WHERE PartyUID='1959665e-b004-4118-8b82-9f81eca03582' AND TypeUID='a9e7c28a-6ff9-45b4-a133-e38d8c7099b1')
    INSERT INTO YAEP_Party_Type_Relation ([PartyUID], [TypeUID], [Status], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn]) VALUES ('1959665e-b004-4118-8b82-9f81eca03582', 'a9e7c28a-6ff9-45b4-a133-e38d8c7099b1', 1, N'tonym', '2023-08-17 07:53:30.523', N'tonym', '2023-08-17 07:53:30.523');

COMMIT TRAN;
