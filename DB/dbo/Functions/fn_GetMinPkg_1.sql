-- =============================================
-- Author:		<Author,,Name>
-- Create date: <Create Date, ,>
-- Description:	<Description, ,>
-- =============================================
CREATE FUNCTION [dbo].[fn_GetMinPkg]
(
	@requestpkg uniqueidentifier 
)
RETURNS uniqueidentifier
AS
BEGIN
declare @minpkg  uniqueidentifier
declare @verionuid uniqueidentifier
select @verionuid=VersionUID from YAEP_Package where uid=@requestpkg and status>0

select @minpkg=yp.uid from YAEP_Package  yp 
inner join YAEP_Package_UOM ypu on yp.UOM=ypu.UID
where VersionUID=@verionuid and ypu.ID in ('SET','PAIR','EACH')  and yp.Status>0
order by ypu.ID desc
RETURN @minpkg
END


