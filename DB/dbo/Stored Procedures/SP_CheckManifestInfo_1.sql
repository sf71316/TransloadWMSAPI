-- =============================================
-- Author:		Willy
-- Create date: 2020-6-24
-- Description:	Check Manifest Info
-- =============================================
CREATE PROCEDURE [dbo].[SP_CheckManifestInfo]
	@Refno as varchar(100),
	@warehouseUID as uniqueidentifier=null
AS
BEGIN
	-- SET NOCOUNT ON added to prevent extra result sets from
	-- interfering with SELECT statements.
	SET NOCOUNT ON;
DECLARE @BolUIDTable TABLE
    (    UID    INT IDENTITY(1,1) PRIMARY KEY,
        boluid    uniqueidentifier
    )
insert into @BolUIDTable select UID from wms_bol  where status>0 and  ManifestUID in
(select uid from wms_manifest where refno=@Refno and Status>0 and (@warehouseUID is  null OR WarehouseUID=@warehouseUID))
select 'WMS_manifest' 'TableName',status,* from WMS_Manifest where UID in (select ManifestUID from WMS_Bol where UID in (select boluid from @BolUIDTable))
select 'WMS_Bol' 'TableName',status,* from WMS_Bol where UID in (select boluid from @BolUIDTable)
select 'WMS_Vessel' 'TableName',status,* from WMS_Vessel where BolUID in (select boluid from @BolUIDTable)  and status>0
select 'WMS_Vessel_Manifest' 'TableName',status,* from WMS_Vessel_Manifest where VesselUID in (select uid from WMS_Vessel where BolUID in (select boluid from @BolUIDTable)  and status>0) and status>0 order by BolUID
SELECT 'WMS_WorkOrder' 'TableName',status,* from WMS_WorkOrder where VesselUID in (select UID from WMS_Vessel where BolUID in (select boluid from @BolUIDTable)) and status>0
select 'WMS_WorkOrder_Pod' 'TableName',WWOP.status,label.Type 'BarcodeType',label.Content 'Barcode',WWOP.* from WMS_WorkOrder_Pod AS WWOP 
left JOIN WMS_Label label ON WWOP.BarcodeUID=label.UID AND Label.Status>0 
where WWOP.WorkOrderUID in (SELECT UID from WMS_WorkOrder where VesselUID in (select UID from WMS_Vessel where BolUID in (select boluid from @BolUIDTable))) and WWOP.Status>0 
order by WorkOrderUID,label.content
select DISTINCT 'WMS_WorkOrder_Payload' 'TableName',status,* from WMS_WorkOrder_Payload where WorkOrderUID in (SELECT UID from WMS_WorkOrder where VesselUID in (select UID from WMS_Vessel where BolUID in (select boluid from @BolUIDTable))) and Status>0 order by ItemUID

SELECT 'WMS_Ticket' 'TableName',status,*  from WMS_Ticket where workorderuid in ((SELECT UID from WMS_WorkOrder where VesselUID
in (select UID from WMS_Vessel where BolUID in (select boluid from @BolUIDTable)))) and status>0 order by type,ServiceItemUID
SELECT 'WMS_TicketInfo' 'TableName',status,* from WMS_TicketInfo wti where wti.TicketUID in
 (SELECT UID  from WMS_Ticket where workorderuid in (
 (SELECT UID from WMS_WorkOrder where VesselUID in (select UID from WMS_Vessel where BolUID in (select boluid from @BolUIDTable))))) and wti.status>0
 order by wti.type,wti.ticketuid,wti.status


 
END
