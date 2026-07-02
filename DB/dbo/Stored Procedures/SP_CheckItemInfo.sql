-- =============================================
-- Author:		Willy
-- Create date: 2002-6-24 
-- Description:	Check Item info
-- =============================================
CREATE PROCEDURE [dbo].[SP_CheckItemInfo]
	@itemid as varchar(100)
AS
BEGIN
	SET NOCOUNT ON;
	
DECLARE  @itemUIDs AS TABLE
(
   UID uniqueidentifier
)
INSERT INTO @itemUIDs
SELECT YI.UID
FROM YAEP_ITEM AS YI
WHERE (YI.ID LIKE @itemid+'%') OR(TRY_CONVERT(uniqueidentifier ,@itemid) IS NOT NULL AND YI.UID=TRY_CONVERT(uniqueidentifier ,@itemid)) AND YI.Status>0
ORDER BY YI.ID

SELECT YI.UID 'ItemUID',YG.id 'GroupName',YI.ID 'ItemID',YI.Name 'ItemName',YI.Description,YI.Status  FROM YAEP_ITEM AS YI
INNER JOIN YAEP_Group AS YG ON YI.GroupUID=YG.UID
WHERE YI.uid in (SELECT UID FROM @itemUIDs)
ORDER BY YI.ID

SELECT YI.ID 'ItemID',Concat('Ver ', YPV.SerialNumber) 'PKG Version',YP.UID,YP.ParentUID,YP.ID,YP.Quantity,YP.SCC14,YP.PUOM,YPV.CreatedBy 'Ver CreatedBy',YPV.CreatedOn 'Ver CreatedOn'
FROM YAEP_ITEM AS YI
INNER JOIN YAEP_Package AS YP ON YI.UID=YP.ItemUID 
INNER JOIN YAEP_Package_Version AS YPV ON YPV.UID=YP.VersionUID
WHERE YI.uid in (SELECT UID FROM @itemUIDs) AND YP.Status>0 AND YPV.Status>0
ORDER BY YI.ID,YPV.SerialNumber



SELECT YI.ID 'ItemID',YIP.Name,YIP.Value FROM YAEP_ITEM AS YI
INNER JOIN YAEP_Group AS YG ON YI.GroupUID=YG.UID
INNER JOIN YAEP_Item_Properties AS YIP ON YIP.ItemUID=YI.UID 
WHERE YI.uid in (SELECT UID FROM @itemUIDs)
ORDER BY YI.ID
END