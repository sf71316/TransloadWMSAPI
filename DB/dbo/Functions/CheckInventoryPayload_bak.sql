-- =============================================
-- Author:		Willy
-- Create date: 2020/6/17
-- Description:	檢查inventory、payload 是否持平
--	            包裝以最小包裝與Inventory join
-- =============================================
CREATE FUNCTION [dbo].[CheckInventoryPayload_bak]
(	
	@itemid varchar(max),
	@locid int=null
)
RETURNS TABLE 
AS
RETURN 
(
	
select 
T.ItemUID,T.ID,T.WarehouseUID,T.WarehouseID,T.WarehouseName,T.SlotName,T.SlotUID,
I.onhand 'WI.Onhand',I.Package 'WI.Package',ISNULL(T.onhand,0) 'WP.Onhand',T.Package 'WP.Package',I.PackageUID 'PackageUID',
ISNULL(A.onhand,0) 'Allocated',ISNULL(O.onhand,0) 'OffPosition',
(I.onhand-(ISNULL(T.onhand,0)+ISNULL(A.onhand,0)+ISNULL(O.onhand,0))) diff 
from 
(
select wp.ItemUID,yi.ID,ws.uid 'SlotUID',Concat(yp.ID,' (Ver',ypv.SerialNumber,')') 'Package',
SUM(wp.Quantity) onhand ,[dbo].[fn_GetMinPkg] (wp.PackageUID) minpkg,ww.ID WarehouseName,ww.UID WarehouseUID,ws.Name 'SlotName',
wlm.WarehouseID
from WMS_PayLoad AS  wp
inner join WMS_Slot AS ws on wp.SlotUID=ws.UID AND WS.Status>0
inner join WMS_Warehouse AS ww on ws.WarehouseUID=ww.UID AND ww.Status>0
inner join WMS_LocationMapping wlm on ww.uid=wlm.WarehouseUID
inner join YAEP_Item AS yi on yi.UID=wp.ItemUID AND yi.Status>0
inner join YAEP_Package AS yp on yp.uid=wp.PackageUID AND yp.Status>0
inner join YAEP_Package_Version AS ypv on yp.VersionUID=ypv.UID and ypv.Status>0
where wp.Type=1 and wp.Status=500 
and(yi.ID in (select KeyID from GetKeyListTable(@itemid)) OR @itemid is NULL) and (@locid is null OR wlm.WarehouseID in (select KeyID from GetKeyListTable(@locid)))
group by wp.ItemUID,yi.ID,ws.name,ws.uid,yp.id,ypv.SerialNumber,wp.PackageUID,ww.ID,ww.UID ,wlm.WarehouseID
)AS T
left join (
 select 
wi.ItemUID,yi.ID,SUM(wi.Qty) onhand,ws.name 'SlotName',ws.uid 'SlotUID' ,
Concat(yp.ID,' (Ver',ypv.SerialNumber,')') 'Package',wi.PackageUID
from WMS_Inventory wi 
inner join WMS_Slot AS ws on wi.SlotUID=ws.UID AND WS.Status>0
inner join YAEP_Item AS yi on yi.UID= wi.itemuid AND yi.Status>0
inner join YAEP_Package AS yp on yp.uid=wi.PackageUID AND yp.Status>0
inner join YAEP_Package_Version AS ypv on yp.VersionUID=ypv.UID and ypv.Status>0
where 
wi.Status>0 
and (yi.ID in (select KeyID from GetKeyListTable(@itemid)) OR @itemid is NULL) 
group by wi.ItemUID,yi.ID,wi.slotuid,ws.name,ws.uid,yp.id,ypv.SerialNumber,wi.PackageUID
) AS I ON T.ID=I.ID and T.SlotUID=I.SlotUID and I.PackageUID=T.minpkg
left join (
select wp.ItemUID,yi.ID,ws.uid 'SlotUID',[dbo].[fn_GetMinPkg] (wp.PackageUID) minpkg,
SUM(wp.Quantity) onhand from WMS_PayLoad AS  wp
inner join WMS_Slot AS ws on wp.SlotUID=ws.UID AND WS.Status>0
inner join YAEP_Item AS yi on yi.UID=wp.ItemUID AND yi.Status>0
where wp.Type=2 and wp.Status=500 
and (yi.ID in (select KeyID from GetKeyListTable(@itemid)) OR @itemid is NULL)
group by wp.ItemUID,yi.ID,ws.name,ws.uid,wp.PackageUID
) AS A ON T.ItemUID=A.ItemUID and A.SlotUID=T.SlotUID and I.PackageUID=A.minpkg
left join (
select wp.ItemUID,yi.ID,ws.uid 'SlotUID',[dbo].[fn_GetMinPkg] (wp.PackageUID) minpkg,
SUM(wp.Quantity) onhand from WMS_PayLoad AS  wp
inner join WMS_Slot AS ws on wp.SlotUID=ws.UID AND WS.Status>0
inner join YAEP_Item AS yi on yi.UID=wp.ItemUID AND yi.Status>0
where wp.Type in (1,2) and wp.Status=400 
and (yi.ID in (select KeyID from GetKeyListTable(@itemid)) OR @itemid is NULL)
group by wp.ItemUID,yi.ID,ws.name,ws.uid,wp.PackageUID
) AS O ON T.ItemUID=O.ItemUID and O.SlotUID=T.SlotUID and I.PackageUID=O.minpkg


)

