-- =============================================
-- Author:		Willy
-- Create date: 2020/6/17
-- Description:	檢查inventory、payload 是否持平(不考慮兩邊包裝型態
--	            已修改Allocated 包裝以最小包裝與Inventory join
-- =============================================
CREATE FUNCTION [dbo].[__CheckInventoryPayloadReverse]
(	
	@itemid varchar(max),
	@locid varchar(max)=null
)
RETURNS TABLE 
AS
RETURN 
(
	select 
T.ItemUID,T.ID,T.WarehouseUID,T.WarehouseID,T.WarehouseName,T.LocationID,T.SlotName,T.SlotUID,T.InventoryType InventoryTypeName,
T.onhand 'WI.Onhand',T.Package 'WI.Package',ISNULL(R.onhand,0) 'WP.Onhand',R.Package 'WP.Package',
T.PackageUID 'PackageUID',
T.Type InventoryType, 
ISNULL(A.onhand,0) 'Allocated'
,ISNULL(S1.onhand,0) 'Salvage',ISNULL(S2.onhand,0) 'Shrinkage',ISNULL(S3.onhand,0) 'AsIs',ISNULL(S4.onhand,0) 'Sample'
,ISNULL(O.onhand,0) 'OffPosition',
(T.onhand-(ISNULL(R.minpkgQty,0)+ISNULL(A.minpkgQty,0)+ISNULL(O.minpkgQty,0)+ISNULL(S1.minpkgQty,0)+ISNULL(S2.minpkgQty,0)+ISNULL(S3.minpkgQty,0)+ISNULL(S4.minpkgQty,0))) diff 
from 
(
--WMS_Inventory
select [dbo].[fn_GetInventoryType](wi.Type) InventoryType,wi.Type,
wi.ItemUID,yi.ID,SUM(wi.Qty) onhand,ws.name 'SlotName',ws.uid 'SlotUID' ,ww.ID WarehouseName,ww.UID WarehouseUID,
Concat(yp.ID,' (Ver',ypv.SerialNumber,')') 'Package',wi.PackageUID,wlm.WarehouseID,wlm.LocationID
from WMS_Inventory wi 
inner join WMS_Slot AS ws on wi.SlotUID=ws.UID AND WS.Status>0
inner join WMS_Warehouse AS ww on ws.WarehouseUID=ww.UID AND ww.Status>0
inner join WMS_LocationMapping wlm on ww.uid=wlm.WarehouseUID
inner join YAEP_Item AS yi on yi.UID= wi.itemuid AND yi.Status>0
inner join YAEP_Package AS yp on yp.uid=wi.PackageUID AND yp.Status>0
inner join YAEP_Package_Version AS ypv on yp.VersionUID=ypv.UID and ypv.Status>0
where 
wi.Status>0 
and (yi.ID in (select KeyID from GetKeyListTable(@itemid)) OR @itemid is NULL) and (@locid is null OR wlm.WarehouseID in (select KeyID from GetKeyListTable(@locid)))
group by wi.ItemUID,yi.ID,wi.slotuid,ws.name,ws.uid,ww.ID,ww.UID,yp.id,ypv.SerialNumber,wi.PackageUID,wlm.WarehouseID,wi.Type,wlm.LocationID
)T
left join (
--WMS_Payload Payloadtype=onhand
select wp.ItemUID,yi.ID,ws.uid 'SlotUID',Concat(yp.ID,' (Ver',ypv.SerialNumber,')') 'Package',
SUM(wp.Quantity) onhand  ,myp.UID 'minpkg',[dbo].[fn_Calminipkgqty](myp.UID,wp.PackageUID,SUM(wp.Quantity)) 'minpkgQty'
,wp.Type PayloadType
from WMS_PayLoad AS  wp
inner join WMS_Slot AS ws on wp.SlotUID=ws.UID AND WS.Status>0
inner join YAEP_Item AS yi on yi.UID=wp.ItemUID AND yi.Status>0
inner join YAEP_Package AS yp on yp.uid=wp.PackageUID AND yp.Status>0
inner join YAEP_Package_Version AS ypv on yp.VersionUID=ypv.UID and ypv.Status>0
inner join YAEP_Package as myp on myp.ItemUID=yi.UID  and myp.VersionUID=ypv.UID and myp.ID in ('SET','EACH','PAIR') and myp.Status>0
where wp.Type=1 and wp.Status in (500 ,100)
and(yi.ID in (select KeyID from GetKeyListTable(@itemid)) OR @itemid is NULL)
group by wp.ItemUID,yi.ID,ws.name,ws.uid,yp.id,ypv.SerialNumber,wp.PackageUID,wp.Type,myp.UID

) AS R ON T.ID=R.ID and T.SlotUID=R.SlotUID and T.PackageUID=R.minpkg AND T.Type=R.PayloadType
left join (
--WMS_Payload Payloadtype=Allocated
select wp.ItemUID,yi.ID,ws.uid 'SlotUID',[dbo].[fn_GetMinPkg] (wp.PackageUID) minpkg,
SUM(wp.Quantity) onhand ,[dbo].[fn_Calminipkgqty](myp.UID,wp.PackageUID,SUM(wp.Quantity)) 'minpkgQty'
from WMS_PayLoad AS  wp
inner join WMS_Slot AS ws on wp.SlotUID=ws.UID AND WS.Status>0
inner join YAEP_Item AS yi on yi.UID=wp.ItemUID AND yi.Status>0
inner join YAEP_Package AS yp on yp.uid=wp.PackageUID AND yp.Status>0
inner join YAEP_Package_Version AS ypv on yp.VersionUID=ypv.UID and ypv.Status>0
inner join YAEP_Package as myp on myp.ItemUID=yi.UID  and myp.VersionUID=ypv.UID and myp.ID in ('SET','EACH','PAIR') and myp.Status>0
where wp.Type=2 and wp.Status=500 
and (yi.ID in (select KeyID from GetKeyListTable(@itemid)) OR @itemid is NULL)
group by wp.ItemUID,yi.ID,ws.name,ws.uid,wp.PackageUID,myp.UID
) AS A ON T.ItemUID=A.ItemUID and T.SlotUID=A.SlotUID and T.PackageUID=A.minpkg and T.Type=1
left join (
--WMS_Payload Salvage
select wp.ItemUID,yi.ID,ws.uid 'SlotUID',myp.UID minpkg,
SUM(wp.Quantity) onhand ,[dbo].[fn_GetInventoryType](wp.Type) PayloadType,wp.Type
,[dbo].[fn_Calminipkgqty](myp.UID,wp.PackageUID,SUM(wp.Quantity)) 'minpkgQty'
from WMS_PayLoad AS  wp
inner join WMS_Slot AS ws on wp.SlotUID=ws.UID AND WS.Status>0
inner join YAEP_Item AS yi on yi.UID=wp.ItemUID AND yi.Status>0
inner join YAEP_Package AS yp on yp.uid=wp.PackageUID AND yp.Status>0
inner join YAEP_Package_Version AS ypv on yp.VersionUID=ypv.UID and ypv.Status>0
inner join YAEP_Package as myp on myp.ItemUID=yi.UID  and myp.VersionUID=ypv.UID and myp.ID in ('SET','EACH','PAIR') and myp.Status>0
where wp.Type IN(5) and wp.Status=500 
and (yi.ID in (select KeyID from GetKeyListTable(@itemid)) OR @itemid is NULL)
group by wp.ItemUID,yi.ID,ws.name,ws.uid,wp.PackageUID,wp.Type,myp.UID 

) AS S1 ON T.ItemUID=S1.ItemUID and T.SlotUID=S1.SlotUID and T.PackageUID=S1.minpkg AND T.Type=S1.Type
left join (
--WMS_Payload Payloadtype=Shrinkage
select wp.ItemUID,yi.ID,ws.uid 'SlotUID',myp.UID minpkg,
SUM(wp.Quantity) onhand ,wp.Type,[dbo].[fn_GetInventoryType](wp.Type) PayloadType
,[dbo].[fn_Calminipkgqty](myp.UID,wp.PackageUID,SUM(wp.Quantity)) 'minpkgQty'
from WMS_PayLoad AS  wp
inner join WMS_Slot AS ws on wp.SlotUID=ws.UID AND WS.Status>0
inner join YAEP_Item AS yi on yi.UID=wp.ItemUID AND yi.Status>0
inner join YAEP_Package AS yp on yp.uid=wp.PackageUID AND yp.Status>0
inner join YAEP_Package_Version AS ypv on yp.VersionUID=ypv.UID and ypv.Status>0
inner join YAEP_Package as myp on myp.ItemUID=yi.UID  and myp.VersionUID=ypv.UID and myp.ID in ('SET','EACH','PAIR') and myp.Status>0
where wp.Type IN(6) and wp.Status=500 
and (yi.ID in (select KeyID from GetKeyListTable(@itemid)) OR @itemid is NULL)
group by wp.ItemUID,yi.ID,ws.name,ws.uid,wp.PackageUID,wp.Type,myp.UID

) AS S2 ON T.ItemUID=S2.ItemUID and T.SlotUID=S2.SlotUID and T.PackageUID=S2.minpkg AND T.Type=S2.Type
left join (
--WMS_Payload Payloadtype=AsIs
select wp.ItemUID,yi.ID,ws.uid 'SlotUID',[dbo].[fn_GetMinPkg] (wp.PackageUID) minpkg,
SUM(wp.Quantity) onhand ,wp.Type,myp.UID PayloadType,[dbo].[fn_Calminipkgqty](myp.UID,wp.PackageUID,SUM(wp.Quantity)) 'minpkgQty'
from WMS_PayLoad AS  wp
inner join WMS_Slot AS ws on wp.SlotUID=ws.UID AND WS.Status>0
inner join YAEP_Item AS yi on yi.UID=wp.ItemUID AND yi.Status>0
inner join YAEP_Package AS yp on yp.uid=wp.PackageUID AND yp.Status>0
inner join YAEP_Package_Version AS ypv on yp.VersionUID=ypv.UID and ypv.Status>0
inner join YAEP_Package as myp on myp.ItemUID=yi.UID  and myp.VersionUID=ypv.UID and myp.ID in ('SET','EACH','PAIR') and myp.Status>0
where wp.Type IN(7) and wp.Status=500 
and (yi.ID in (select KeyID from GetKeyListTable(@itemid)) OR @itemid is NULL)
group by wp.ItemUID,yi.ID,ws.name,ws.uid,wp.PackageUID,wp.Type,myp.UID

) AS S3 ON T.ItemUID=S3.ItemUID and T.SlotUID=S3.SlotUID and T.PackageUID=S3.minpkg AND T.Type=S3.Type
left join (
--WMS_Payload Payloadtype=Sample

select wp.ItemUID,yi.ID,ws.uid 'SlotUID',[dbo].[fn_GetMinPkg] (wp.PackageUID) minpkg,
SUM(wp.Quantity) onhand ,wp.Type,myp.UID PayloadType,[dbo].[fn_Calminipkgqty](myp.UID,wp.PackageUID,SUM(wp.Quantity)) 'minpkgQty'
from WMS_PayLoad AS  wp
inner join WMS_Slot AS ws on wp.SlotUID=ws.UID AND WS.Status>0
inner join YAEP_Item AS yi on yi.UID=wp.ItemUID AND yi.Status>0
inner join YAEP_Package AS yp on yp.uid=wp.PackageUID AND yp.Status>0
inner join YAEP_Package_Version AS ypv on yp.VersionUID=ypv.UID and ypv.Status>0
inner join YAEP_Package as myp on myp.ItemUID=yi.UID  and myp.VersionUID=ypv.UID and myp.ID in ('SET','EACH','PAIR') and myp.Status>0
where wp.Type IN(8) and wp.Status=500 
and (yi.ID in (select KeyID from GetKeyListTable(@itemid)) OR @itemid is NULL)
group by wp.ItemUID,yi.ID,ws.name,ws.uid,wp.PackageUID,wp.Type,myp.UID

) AS S4 ON T.ItemUID=S4.ItemUID and T.SlotUID=S4.SlotUID and T.PackageUID=S4.minpkg AND T.Type=S4.Type
left join (
--WMS_Payload Payloadstatus=Offposition
select wp.ItemUID,yi.ID,ws.uid 'SlotUID',myp.UID minpkg,
SUM(wp.Quantity) onhand,[dbo].[fn_Calminipkgqty](myp.UID,wp.PackageUID,SUM(wp.Quantity)) 'minpkgQty'
from WMS_PayLoad AS  wp
inner join WMS_Slot AS ws on wp.SlotUID=ws.UID AND WS.Status>0
inner join YAEP_Item AS yi on yi.UID=wp.ItemUID AND yi.Status>0
inner join YAEP_Package AS yp on yp.uid=wp.PackageUID AND yp.Status>0
inner join YAEP_Package_Version AS ypv on yp.VersionUID=ypv.UID and ypv.Status>0
inner join YAEP_Package as myp on myp.ItemUID=yi.UID  and myp.VersionUID=ypv.UID and myp.ID in ('SET','EACH','PAIR') and myp.Status>0
where wp.Type in (1,2) and wp.Status=400 
and (yi.ID in (select KeyID from GetKeyListTable(@itemid)) OR @itemid is NULL)
group by wp.ItemUID,yi.ID,ws.name,ws.uid,wp.PackageUID,myp.UID

) AS O ON T.ItemUID=O.ItemUID and T.SlotUID=O.SlotUID and T.PackageUID=O.minpkg AND T.Type=1


)