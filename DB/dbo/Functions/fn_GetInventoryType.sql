
-- =============================================
-- Author:		<Author,,Name>
-- Create date: <Create Date, ,>
-- Description:	<Description, ,>
-- =============================================
CREATE FUNCTION [dbo].[fn_GetInventoryType]
(
	@value int
)
RETURNS varchar(10)
AS
BEGIN
declare @type varchar(10)

select  @type=(CASE @value
WHEN 1 THEN 'Stock'
WHEN 5 THEN 'Salvage'
WHEN 6 THEN 'Shrinkage'
WHEN 7 THEN 'AsIs'
WHEN 8 THEN 'Sample'
ELSE 'Allocated'
END) 


RETURN @type
END


