CREATE PROCEDURE SP_CheckInventoryDifference_PayloadReturn
AS
BEGIN
	-- SET NOCOUNT ON added to prevent extra result sets from
	-- interfering with SELECT statements.
	SET NOCOUNT ON;

   
select *
,(CASE WHEN diff<>0
THEN  
--'INSERT INTO WMS_Inventory SET Qty='+cast([WP.Onhand]+Allocated+OffPosition as varchar(100))
--+' WHERE Status>0 AND Itemuid='''+cast(ItemUID as varchar(100))+''' AND Slotuid='''+cast(SlotUID as varchar(100))+''' '
'INSERT INTO WMS_INVENTORY VALUES(newid(),'''+cast(SlotUID as varchar(100))+''','''+cast(PackageUID as varchar(100))+
''','''+cast(WarehouseUID as varchar(100))+''',100,100,'''+cast(ItemUID as varchar(100))+''','+cast(diff*-1 as varchar(100))+
',''SYS'',getdate(),null,null)'
ELSE ''
END) ModifiedSQL
from CheckInventoryPayloadReverse(null,15603)
where diff<>0
order by id


;


select
 
 wp.ItemUID,SUM(wp.Quantity) 'UnAssignedOnhand'
from WMS_PayLoad wp
left join WMS_WorkOrder_Payload wwopl on wp.UID=wwopl.PayloadUID
left join WMS_WorkOrder wwo  on wwo.UID=wwopl.WorkOrderUID
left join WMS_Manifest wm on wm.UID=wwo.ManifestUID
LEFT join WMS_Vessel wv on wwo.VesselUID=wv.UID
LEFT join WMS_TicketInfo wti on wti.WorkOrderPayloadUID=wwopl.UID
inner join YAEP_Item yi on yi.UID=wp.ItemUID
inner join WMS_Slot ws on ws.UID=wp.SlotUID and ws.WarehouseUID='35C8D835-D584-41FD-8669-B48623196B8F'
where 
wp.Type=2 and wp.Status =500 and (wm.UID is null  or wv.UID is null) 
group by wp.ItemUID
END
