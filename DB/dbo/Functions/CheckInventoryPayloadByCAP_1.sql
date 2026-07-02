
-- =============================================
-- Author:		Willy
-- Create date: 2020/6/17
-- Description:	檢查inventory、payload 是否持平
--	            包裝以最小包裝與Inventory join
-- =============================================
CREATE FUNCTION [dbo].[CheckInventoryPayloadByCAP]
(
		
)
RETURNS @return TABLE(
	ItemUID UNIQUEIDENTIFIER,
	ID varchar(30),
	WarehouseUID UNIQUEIDENTIFIER,
	WarehouseID varchar(30),
	WarehouseName varchar(30),
	SlotName varchar(30),
	SlotUID UNIQUEIDENTIFIER,
	[WI.Onhand] int,
	[WI.Package] varchar(30),
	[WP.Onhand] int,
	InventoryTypeName varchar(30),
	InventoryType int,
	Locationid int,
	[WP.Package] varchar(30),
	[PackageUID] UNIQUEIDENTIFIER,
	[Allocated] int,
	[Salvage] int,
	[Shrinkage] int,
	[AsIs] int,
	[Sample] int,
	[OffPosition] int,
	[diff] int
)
AS
BEGIN
    declare @locids VARCHAR(max)=null
	SELECT @locids =STUFF(
	(select ',' + CONVERT(NVARCHAR(300), WarehouseID) 
	                            FROM WMS_LocationMapping 
	                            WHERE WarehouseID<166666
	                            FOR xml path('')),1,1,'')
      INSERT INTO @return (
	  ItemUID,ID,WarehouseUID,WarehouseID,WarehouseName,SlotName,SlotUID,[WI.Onhand],
	  [WI.Package],[WP.Onhand],[WP.Package],PackageUID,Allocated,Salvage,Shrinkage,AsIs,Sample,OffPosition,diff,
	  InventoryTypeName,InventoryType,Locationid)
     select 
	  ItemUID,ID,WarehouseUID,WarehouseID,WarehouseName,SlotName,SlotUID,[WI.Onhand],
	  [WI.Package],[WP.Onhand],[WP.Package],PackageUID,Allocated,Salvage,Shrinkage,AsIs,Sample,OffPosition,diff, 
	  InventoryTypeName,InventoryType,Locationid
	 from CheckInventoryPayloadReverse(null,@locids)
	RETURN
END





--RETURN
--(
--   
--
--
--)



