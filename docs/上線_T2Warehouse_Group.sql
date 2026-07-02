/* ================================================================
   T2 Warhouse — Group + Warehouse 資料 (來源 staging 192.168.1.21/WMS)
   目標：正式機 13.57.134.182/WMS。前置：Trucking2000(9b4ad97d) 需先存在(見另一腳本)；
   DefaultRole 34c7b887 正式機已存在(21DG TX 群組共用)。幂等可重跑。
   ================================================================ */
SET XACT_ABORT ON;
BEGIN TRAN;

/* === (1) 倉庫群組 YAEP_Group（你要的 t2-warehouse group）=== */
/* ---- YAEP_Group (1 rows) ---- */
IF NOT EXISTS (SELECT 1 FROM YAEP_Group WHERE UID='2bb00716-83d5-4df1-9bc8-fa0d1a92a116')
    INSERT INTO YAEP_Group ([UID], [ID], [ParentUID], [Name], [Description], [Abbrev], [Type], [Status], [Sort], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn], [DefaultRoleUID]) VALUES ('2bb00716-83d5-4df1-9bc8-fa0d1a92a116', N'T2 Warhouse', '9b4ad97d-2196-44e0-85c3-5f734d818350', N'T2 Warhouse', N'T2 Warhouse', NULL, 400, 1, 0, N'ApiTester', '2020-04-22 02:43:48.567', N'ApiTester', '2020-04-22 02:43:48.567', '34c7b887-e74e-4d50-9b03-a1bb9128071c');

/* === (2) 實際倉庫記錄 WMS_Warehouse（收貨 WarehouseUID 用，無此筆倉不能運作）=== */
/* ---- WMS_Warehouse (1 rows) ---- */
IF NOT EXISTS (SELECT 1 FROM WMS_Warehouse WHERE UID='4598f8e2-4287-4841-b232-c4c710e4fbcf')
    INSERT INTO WMS_Warehouse ([UID], [GroupUID], [Type], [ID], [Name], [Phone], [Country], [Fax], [State], [City], [Mail], [Zip], [Address], [Volume], [PhotoUID], [TimeZone], [Status], [Contact], [Description], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn]) VALUES ('4598f8e2-4287-4841-b232-c4c710e4fbcf', '2bb00716-83d5-4df1-9bc8-fa0d1a92a116', 100, N'T2 Warhouse', N'T2 Warhouse', N'', N'USA', NULL, NULL, NULL, NULL, NULL, NULL, 999999.0000, '00000000-0000-0000-0000-000000000000', NULL, 100, N'', NULL, NULL, '2021-06-22 00:00:00.000', NULL, '2021-06-22 00:00:00.000');

COMMIT TRAN;
