CREATE VIEW dbo.View_WarehouseOnhandInfo
AS
SELECT          wi.UID AS UID, yi.ID AS 'prod_id', SUM(wi.Qty) AS 'qty_on_hand', ws.name 'location_id', 
                            wi.ModifiedOn AS 'update_date', wlm.Locationid AS 'loc', wlm.WarehouseID AS 'locid'
FROM              WMS_Inventory wi INNER JOIN
                            WMS_Slot AS ws ON wi.SlotUID = ws.UID AND WS.Status > 0 INNER JOIN
                            WMS_Warehouse AS ww ON ws.WarehouseUID = ww.UID AND ww.Status > 0 INNER JOIN
                            WMS_LocationMapping wlm ON ww.uid = wlm.WarehouseUID INNER JOIN
                            YAEP_Item AS yi ON yi.UID = wi.itemuid AND yi.Status > 0 INNER JOIN
                            YAEP_Package AS yp ON yp.uid = wi.PackageUID AND yp.Status > 0 INNER JOIN
                            YAEP_Package_Version AS ypv ON yp.VersionUID = ypv.UID AND ypv.Status > 0 LEFT JOIN
                                (SELECT          ItemUID, value
                                  FROM               YAEP_Item_Properties
                                  WHERE           Name = 'ActualProduct'
                                  GROUP BY    ItemUID, value) AS yip ON yip.ItemUID = yi.UID
WHERE          wi.Status > 0 AND  yip.Value IS NULL
GROUP BY   wi.ItemUID, yi.ID, wi.slotuid, ws.name, ws.uid, ww.ID, yp.id, wlm.WarehouseID, wi.ModifiedOn, wi.UID, 
                            wlm.Locationid
UNION ALL
SELECT          wi.UID AS UID, yip.Value AS 'prod_id', SUM(wi.Qty) AS 'qty_on_hand', ws.name 'location_id', 
                            wi.ModifiedOn AS 'update_date', wlm.Locationid AS 'loc', wlm.WarehouseID AS 'locid'
FROM              WMS_Inventory wi INNER JOIN
                            WMS_Slot AS ws ON wi.SlotUID = ws.UID AND WS.Status > 0 INNER JOIN
                            WMS_Warehouse AS ww ON ws.WarehouseUID = ww.UID AND ww.Status > 0 INNER JOIN
                            WMS_LocationMapping wlm ON ww.uid = wlm.WarehouseUID INNER JOIN
                            YAEP_Item AS yi ON yi.UID = wi.itemuid AND yi.Status > 0 INNER JOIN
                            YAEP_Package AS yp ON yp.uid = wi.PackageUID AND yp.Status > 0 INNER JOIN
                            YAEP_Package_Version AS ypv ON yp.VersionUID = ypv.UID AND ypv.Status > 0 LEFT JOIN
                                (SELECT          ItemUID, value
                                  FROM               YAEP_Item_Properties
                                  WHERE           Name = 'ActualProduct'
                                  GROUP BY    ItemUID, value) AS yip ON yip.ItemUID = yi.UID
WHERE          wi.Status > 0 AND LEN(yip.Value) > 0 AND yi.id = yip.Value + ' - BOX 01'
GROUP BY   wi.ItemUID, yi.ID, wi.slotuid, ws.name, ws.uid, ww.ID, yp.id, wlm.WarehouseID, wi.ModifiedOn, wi.UID, yip.Value, 
                            wlm.Locationid

GO
EXECUTE sp_addextendedproperty @name = N'MS_DiagramPane1', @value = N'[0E232FF0-B466-11cf-A24F-00AA00A3EFFF, 1.00]
Begin DesignProperties = 
   Begin PaneConfigurations = 
      Begin PaneConfiguration = 0
         NumPanes = 4
         Configuration = "(H (1[40] 4[20] 2[20] 3) )"
      End
      Begin PaneConfiguration = 1
         NumPanes = 3
         Configuration = "(H (1 [50] 4 [25] 3))"
      End
      Begin PaneConfiguration = 2
         NumPanes = 3
         Configuration = "(H (1 [50] 2 [25] 3))"
      End
      Begin PaneConfiguration = 3
         NumPanes = 3
         Configuration = "(H (4[30] 2[40] 3) )"
      End
      Begin PaneConfiguration = 4
         NumPanes = 2
         Configuration = "(H (1 [56] 3))"
      End
      Begin PaneConfiguration = 5
         NumPanes = 2
         Configuration = "(H (2[66] 3) )"
      End
      Begin PaneConfiguration = 6
         NumPanes = 2
         Configuration = "(H (4 [50] 3))"
      End
      Begin PaneConfiguration = 7
         NumPanes = 1
         Configuration = "(V (3))"
      End
      Begin PaneConfiguration = 8
         NumPanes = 3
         Configuration = "(H (1[56] 4[18] 2) )"
      End
      Begin PaneConfiguration = 9
         NumPanes = 2
         Configuration = "(H (1 [75] 4))"
      End
      Begin PaneConfiguration = 10
         NumPanes = 2
         Configuration = "(H (1[66] 2) )"
      End
      Begin PaneConfiguration = 11
         NumPanes = 2
         Configuration = "(H (4 [60] 2))"
      End
      Begin PaneConfiguration = 12
         NumPanes = 1
         Configuration = "(H (1) )"
      End
      Begin PaneConfiguration = 13
         NumPanes = 1
         Configuration = "(V (4))"
      End
      Begin PaneConfiguration = 14
         NumPanes = 1
         Configuration = "(V (2))"
      End
      ActivePaneConfig = 5
   End
   Begin DiagramPane = 
      PaneHidden = 
      Begin Origin = 
         Top = 0
         Left = 0
      End
      Begin Tables = 
      End
   End
   Begin SQLPane = 
   End
   Begin DataPane = 
      Begin ParameterDefaults = ""
      End
   End
   Begin CriteriaPane = 
      PaneHidden = 
      Begin ColumnWidths = 11
         Column = 1440
         Alias = 900
         Table = 1170
         Output = 720
         Append = 1400
         NewValue = 1170
         SortType = 1350
         SortOrder = 1410
         GroupBy = 1350
         Filter = 1350
         Or = 1350
         Or = 1350
         Or = 1350
      End
   End
End
', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'VIEW', @level1name = N'View_WarehouseOnhandInfo';


GO
EXECUTE sp_addextendedproperty @name = N'MS_DiagramPaneCount', @value = 1, @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'VIEW', @level1name = N'View_WarehouseOnhandInfo';

