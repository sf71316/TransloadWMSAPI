CREATE VIEW dbo.[View_CheckBOMItem]
AS
SELECT          TOP (100) PERCENT
                                (SELECT          ID
                                  FROM               dbo.WMS_Warehouse
                                  WHERE           (UID = dbo.WMS_Slot.WarehouseUID)) AS WarehouseID, dbo.YAEP_Item.ID AS ProductID, 
                            dbo.WMS_PayLoad.Quantity, dbo.WMS_PayLoad.Type, dbo.YAEP_Package.ID AS PackageID, 
                            dbo.WMS_PayLoad.UID, dbo.WMS_Slot.ID AS SlotID, dbo.WMS_PayLoad.ID AS PayLoadID, 
                            dbo.WMS_PayLoad.VesselUID
FROM              dbo.WMS_PayLoad INNER JOIN
                            dbo.YAEP_Package ON dbo.WMS_PayLoad.PackageUID = dbo.YAEP_Package.UID INNER JOIN
                            dbo.WMS_Slot ON dbo.WMS_PayLoad.SlotUID = dbo.WMS_Slot.UID INNER JOIN
                            dbo.YAEP_Item ON dbo.WMS_PayLoad.ItemUID = dbo.YAEP_Item.UID
WHERE          (dbo.WMS_PayLoad.Status > 0) AND (dbo.YAEP_Package.ID NOT IN ('EACH', 'PAIR', 'SET'))
ORDER BY   dbo.WMS_Slot.WarehouseUID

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
         Configuration = "(H (4 [30] 2 [40] 3))"
      End
      Begin PaneConfiguration = 4
         NumPanes = 2
         Configuration = "(H (1 [56] 3))"
      End
      Begin PaneConfiguration = 5
         NumPanes = 2
         Configuration = "(H (2 [66] 3))"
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
      ActivePaneConfig = 0
   End
   Begin DiagramPane = 
      Begin Origin = 
         Top = 0
         Left = 0
      End
      Begin Tables = 
         Begin Table = "WMS_PayLoad"
            Begin Extent = 
               Top = 6
               Left = 38
               Bottom = 136
               Right = 239
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "YAEP_Package"
            Begin Extent = 
               Top = 6
               Left = 277
               Bottom = 136
               Right = 454
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "WMS_Slot"
            Begin Extent = 
               Top = 6
               Left = 492
               Bottom = 136
               Right = 706
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "YAEP_Item"
            Begin Extent = 
               Top = 6
               Left = 744
               Bottom = 136
               Right = 909
            End
            DisplayFlags = 280
            TopColumn = 0
         End
      End
   End
   Begin SQLPane = 
   End
   Begin DataPane = 
      Begin ParameterDefaults = ""
      End
   End
   Begin CriteriaPane = 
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
', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'VIEW', @level1name = N'View_CheckBOMItem';


GO
EXECUTE sp_addextendedproperty @name = N'MS_DiagramPaneCount', @value = 1, @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'VIEW', @level1name = N'View_CheckBOMItem';

