CREATE VIEW dbo.V_CheckPayloadTranslog
AS
SELECT          WM.RefNo, dbo.WMS_Warehouse.ID AS WarehouseID, dbo.WMS_Warehouse.Name AS WarehouseName, 
                            dbo.WMS_Area.Name AS TargetAreaName, dbo.WMS_Bin.Name AS TargetBinName, 
                            dbo.WMS_Slot.Name AS TargetSlotName, OrignalArea.Name AS OriginalAreaName, 
                            OrignalBin.Name AS OriginalBinName, OrignalSlot.Name AS OriginalSlotName, 
                            dbo.WMS_Vessel.RefNo AS ReceivedVesselRefNo, BOL.Name AS BolNo, Vessel.Name AS VesselNo, 
                            Ticket.ID AS TicketID, dbo.WMS_PayLoad.ModifiedOn AS PayloadModifiedOn, 
                            dbo.WMS_Payload_TransactionLog.UID, dbo.WMS_Payload_TransactionLog.WarehouseUID, 
                            dbo.WMS_Payload_TransactionLog.WorkOrderPodUID, dbo.WMS_Payload_TransactionLog.WorkOrderPayloadUID, 
                            dbo.WMS_Payload_TransactionLog.ItemUID, dbo.WMS_Payload_TransactionLog.PayloadUID, 
                            dbo.WMS_Payload_TransactionLog.QtyBeforeTX, dbo.WMS_Payload_TransactionLog.QtyAfterTX, 
                            dbo.WMS_Payload_TransactionLog.OriginalPackage, dbo.WMS_Payload_TransactionLog.OriginalSlotUID, 
                            dbo.WMS_Payload_TransactionLog.TargetSlotUID, dbo.WMS_Payload_TransactionLog.TargetPackage, 
                            dbo.WMS_Payload_TransactionLog.TicketInfoUID, dbo.WMS_Payload_TransactionLog.Type, 
                            dbo.WMS_Payload_TransactionLog.Status, dbo.WMS_Payload_TransactionLog.Description, 
                            dbo.WMS_Payload_TransactionLog.CreatedBy, dbo.WMS_Payload_TransactionLog.CreatedOn, 
                            dbo.WMS_Payload_TransactionLog.ModifiedBy, dbo.WMS_Payload_TransactionLog.ModifiedOn
FROM              dbo.WMS_Payload_TransactionLog INNER JOIN
                            dbo.WMS_Warehouse ON 
                            dbo.WMS_Warehouse.UID = dbo.WMS_Payload_TransactionLog.WarehouseUID INNER JOIN
                            dbo.WMS_Slot ON dbo.WMS_Slot.UID = dbo.WMS_Payload_TransactionLog.TargetSlotUID INNER JOIN
                            dbo.WMS_Area ON dbo.WMS_Area.UID = dbo.WMS_Slot.AreaUID INNER JOIN
                            dbo.WMS_Bin ON dbo.WMS_Bin.UID = dbo.WMS_Slot.BinUID LEFT OUTER JOIN
                            dbo.WMS_Slot AS OrignalSlot ON OrignalSlot.UID = dbo.WMS_Payload_TransactionLog.OriginalSlotUID AND 
                            dbo.WMS_Payload_TransactionLog.OriginalSlotUID IS NOT NULL LEFT OUTER JOIN
                            dbo.WMS_Area AS OrignalArea ON OrignalArea.UID = OrignalSlot.AreaUID LEFT OUTER JOIN
                            dbo.WMS_Bin AS OrignalBin ON OrignalBin.UID = OrignalSlot.BinUID LEFT OUTER JOIN
                            dbo.WMS_PayLoad ON dbo.WMS_PayLoad.UID = dbo.WMS_Payload_TransactionLog.PayloadUID LEFT OUTER JOIN
                            dbo.WMS_Vessel ON dbo.WMS_Vessel.UID = dbo.WMS_PayLoad.VesselUID AND 
                            dbo.WMS_Vessel.Status > 0 LEFT OUTER JOIN
                            dbo.WMS_WorkOrder_Payload AS wPayload ON dbo.WMS_PayLoad.UID = wPayload.PayloadUID AND 
                            wPayload.Status > 0 LEFT OUTER JOIN
                            dbo.WMS_WorkOrder AS wOrder ON wOrder.UID = wPayload.WorkOrderUID AND wOrder.Status > 0 LEFT OUTER JOIN
                            dbo.WMS_Manifest AS WM ON wOrder.ManifestUID = WM.UID AND WM.Status > 0 LEFT OUTER JOIN
                            dbo.WMS_Vessel AS Vessel ON Vessel.UID = wOrder.VesselUID AND Vessel.Status > 0 LEFT OUTER JOIN
                            dbo.WMS_BOL AS BOL ON BOL.UID = Vessel.BolUID AND BOL.Status > 0 LEFT OUTER JOIN
                            dbo.WMS_TicketInfo AS TicketInfo ON TicketInfo.UID = dbo.WMS_Payload_TransactionLog.TicketInfoUID AND 
                            TicketInfo.Status > 0 LEFT OUTER JOIN
                            dbo.WMS_Ticket AS Ticket ON TicketInfo.TicketUID = Ticket.UID AND Ticket.Status > 0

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
         Begin Table = "WMS_Payload_TransactionLog"
            Begin Extent = 
               Top = 6
               Left = 38
               Bottom = 136
               Right = 257
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "WMS_Warehouse"
            Begin Extent = 
               Top = 6
               Left = 295
               Bottom = 136
               Right = 460
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "WMS_Slot"
            Begin Extent = 
               Top = 6
               Left = 498
               Bottom = 136
               Right = 712
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "WMS_Area"
            Begin Extent = 
               Top = 6
               Left = 750
               Bottom = 136
               Right = 949
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "WMS_Bin"
            Begin Extent = 
               Top = 6
               Left = 987
               Bottom = 136
               Right = 1186
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "OrignalSlot"
            Begin Extent = 
               Top = 6
               Left = 1224
               Bottom = 136
               Right = 1438
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "OrignalArea"
            Begin Extent = 
               Top = 138
               Left = 38
               Bottom = 268
               Right = 23', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'VIEW', @level1name = N'V_CheckPayloadTranslog';


GO
EXECUTE sp_addextendedproperty @name = N'MS_DiagramPane2', @value = N'7
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "OrignalBin"
            Begin Extent = 
               Top = 138
               Left = 275
               Bottom = 268
               Right = 474
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "WMS_PayLoad"
            Begin Extent = 
               Top = 138
               Left = 512
               Bottom = 268
               Right = 713
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "WMS_Vessel"
            Begin Extent = 
               Top = 138
               Left = 751
               Bottom = 268
               Right = 916
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "wPayload"
            Begin Extent = 
               Top = 138
               Left = 954
               Bottom = 268
               Right = 1162
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "wOrder"
            Begin Extent = 
               Top = 138
               Left = 1200
               Bottom = 268
               Right = 1365
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "WM"
            Begin Extent = 
               Top = 270
               Left = 38
               Bottom = 400
               Right = 212
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "Vessel"
            Begin Extent = 
               Top = 270
               Left = 250
               Bottom = 400
               Right = 415
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "BOL"
            Begin Extent = 
               Top = 270
               Left = 453
               Bottom = 400
               Right = 641
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "TicketInfo"
            Begin Extent = 
               Top = 270
               Left = 679
               Bottom = 400
               Right = 898
            End
            DisplayFlags = 280
            TopColumn = 0
         End
         Begin Table = "Ticket"
            Begin Extent = 
               Top = 270
               Left = 936
               Bottom = 400
               Right = 1147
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
', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'VIEW', @level1name = N'V_CheckPayloadTranslog';


GO
EXECUTE sp_addextendedproperty @name = N'MS_DiagramPaneCount', @value = 2, @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'VIEW', @level1name = N'V_CheckPayloadTranslog';

