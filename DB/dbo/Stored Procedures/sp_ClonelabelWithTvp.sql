



CREATE PROC [dbo].[sp_ClonelabelWithTvp]
@DataList TVP_Clone_Label_Parameter READONLY
AS
begin
set nocount on;

insert into [dbo].[WMS_Label](
			[UID],
			[ID],
			[Name], 
			[Type],
			[BelongToType],
			[BelongToUID],
			[FileUID], 
			[Content], 
			[Status],
			[Description],
			[CreatedBy],
			[CreatedOn], 
			[ModifiedBy],
			[ModifiedOn]
		   )
	select  newid(),
			[ID],
			[Name], 
			[Type],
			[BelongToType],
			p.TargetBelongToUID,
			[FileUID], 
			[Content], 
			[Status],
			[Description],
			p.CreatedBy,
			GETUTCDATE(), 
			[ModifiedBy],
			[ModifiedOn] from [WMS_Label] l 
			INNER JOIN @DataList p on l.BelongToUID=p.SourceBelongToUID
			WHERE l.Status>0

end
