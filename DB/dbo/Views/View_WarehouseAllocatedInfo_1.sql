CREATE VIEW dbo.View_WarehouseAllocatedInfo
AS
SELECT          yi.id 'prod_id', WWOPL.Qty 'qty_allocated', ws.Name 'location_id', wm.RefNo 'sono', 
                            WTI.CreatedOn AS 'update_date', newid() 'UID', 0 AS 'Line_no', (CASE WHEN WTI.Status < 500 THEN 1 ELSE 3 END) 
                            Status, WTI.ActQty 'qty_pick', '' AS PalletID, '' AS Pallet_Qty, WWOPL.Qty AS 'OrdQty', '' AS 'StoreID', 
                            WTI.CreatedBy AS 'user_id',WTI.WorkOrderPayloadUID AS 'BelongTo', NULL AS 'ShipViaUid', WLM.LocationID AS loc, 
                            WLM.WarehouseID AS 'locid'
FROM              WMS_Manifest AS WM INNER JOIN
                            WMS_WorkOrder AS WWO ON WM.UID = WWO.ManifestUID AND WWO.Status > 0 INNER JOIN
                            WMS_WorkOrder_Payload AS WWOPL ON WWOPL.WorkOrderUID = WWO.UID AND WWOPL.Status > 0 INNER JOIN
                            WMS_TicketInfo AS WTI ON WTI.WorkOrderPayloadUID = WWOPL.UID AND WTI.Type = 200 AND 
                            WTI.Status >= 200 AND WTI.Status < 500 AND WTI.Status > 0 INNER JOIN
                            WMS_Slot AS WS ON WS.UID = WWOPL.LoadingZoneSlotUID AND WS.Status > 0 INNER JOIN
                            YAEP_ITEM AS YI ON YI.uid = wwopl.ItemUID AND yi.Status > 0 INNER JOIN
                            WMS_LocationMapping WLM ON WLM.WarehouseUID = WM.WarehouseUID LEFT JOIN
                                (SELECT          ItemUID, value
                                  FROM               YAEP_Item_Properties
                                  WHERE           Name = 'ActualProduct'
                                  GROUP BY    ItemUID, value) AS yip ON yip.ItemUID = yi.UID AND yip.Value IS NULL
WHERE          WM.Type = 2 AND WM.Status >= 500
UNION ALL
SELECT          yi.id 'prod_id', WWOPL.Qty 'qty_allocated', ws.Name 'location_id', wm.RefNo 'sono', 
                            WTI.CreatedOn AS 'update_date', newid() 'UID', 0 AS 'Line_no', (CASE WHEN WTI.Status < 500 THEN 1 ELSE 3 END) 
                            Status, WTI.ActQty 'qty_pick', '' AS PalletID, '' AS Pallet_Qty, WWOPL.Qty AS 'OrdQty', '' AS 'StoreID', 
                            WTI.CreatedBy AS 'user_id', newid() AS 'BelongTo', NULL AS 'ShipViaUid', WLM.LocationID AS loc, 
                            WLM.WarehouseID AS 'locid'
FROM              WMS_Manifest AS WM INNER JOIN
                            WMS_WorkOrder AS WWO ON WM.UID = WWO.ManifestUID AND WWO.Status > 0 INNER JOIN
                            WMS_WorkOrder_Payload AS WWOPL ON WWOPL.WorkOrderUID = WWO.UID AND WWOPL.Status > 0 INNER JOIN
                            WMS_TicketInfo AS WTI ON WTI.WorkOrderPayloadUID = WWOPL.UID AND WTI.Type = 200 AND 
                            WTI.Status >= 200 AND WTI.Status < 500 AND WTI.Status > 0 INNER JOIN
                            WMS_Slot AS WS ON WS.UID = WWOPL.LoadingZoneSlotUID AND WS.Status > 0 INNER JOIN
                            YAEP_ITEM AS YI ON YI.uid = wwopl.ItemUID AND yi.Status > 0 INNER JOIN
                            WMS_LocationMapping WLM ON WLM.WarehouseUID = WM.WarehouseUID LEFT JOIN
                                (SELECT          ItemUID, value
                                  FROM               YAEP_Item_Properties
                                  WHERE           Name = 'ActualProduct'
                                  GROUP BY    ItemUID, value) AS yip ON yip.ItemUID = yi.UID AND yip.Value IS NULL
WHERE          WM.Type = 2 AND WM.Status >= 400 AND LEN(yip.Value) > 0 AND yi.id = yip.Value + ' - BOX 01'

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
', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'VIEW', @level1name = N'View_WarehouseAllocatedInfo';


GO
EXECUTE sp_addextendedproperty @name = N'MS_DiagramPaneCount', @value = 1, @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'VIEW', @level1name = N'View_WarehouseAllocatedInfo';

