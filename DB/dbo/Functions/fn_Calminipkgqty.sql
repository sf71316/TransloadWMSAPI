-- =============================================
-- Author:		<Author,,Name>
-- Create date: <Create Date, ,>
-- Description:	<Description, ,>
-- =============================================
CREATE FUNCTION [dbo].[fn_Calminipkgqty]
(
	
	@minpkg uniqueidentifier ,
	@targetpkg uniqueidentifier,
	@Qty int
)
RETURNS int
AS
BEGIN
declare @minqty int=0
declare @Temp TABLE (
UID uniqueidentifier , 
ItemUID uniqueidentifier , 
PackageName varchar(50),
PackageVerUID uniqueidentifier,
Quantity int , 
ParentUID uniqueidentifier,
[level] int
)
IF @minpkg=@targetpkg 
	BEGIN
		SET @minqty=@qty
	END
ELSE 
	BEGIN
		;WITH x AS
		(
		    -- anchor:
		    SELECT y.UID,y.ItemUID,y.ID,y.quantity,y.ParentUID,VersionUID, [level] = 0
		    FROM yaep_package y 
			WHERE ParentUID IS NULL and status >0 and VersionUID=(select top 1 VersionUID from yaep_package where uid=@minpkg)
		    UNION ALL
		    -- recursive:
		    SELECT t.UID,t.ItemUID, t.ID,t.quantity, t.ParentUID,t.VersionUID, [level] = x.[level] + 1
		    FROM x INNER JOIN yaep_package AS t
		    ON t.ParentUID = x.UID
			where t.status >0
		)
		insert into @Temp(UID,ItemUID,PackageName,ParentUID,PackageVerUID,level,Quantity)
		SELECT UID,ItemUID,ID, ParentUID,VersionUID, [level],quantity FROM x
		ORDER BY itemuid,[level]
		
		select  @minqty=CEILING(
		CASE WHEN MIN(Quantity) = 0 THEN 0
		 WHEN MIN(Quantity) > 0 THEN EXP(SUM(LOG(NULLIF(Quantity, 0))))
		         END)*@Qty
		from @Temp where level>(select level from @Temp where uid=@targetpkg )
	END
RETURN @minqty
END