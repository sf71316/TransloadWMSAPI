CREATE PROC dbo.sp_InsertTicketInfoAssigneeRelationWithTvp
@DataList TVP_TicketInfoAssigneeRelation READONLY
AS
begin
set nocount on;

insert into [dbo].[WMS_TicketInfo_Assignee_Relation](
			[UID]
           ,[GroupUID]
           ,[TicketInfoUID]
           ,[Status]
           ,[Description]
           ,[CreatedBy]
           ,[CreatedOn]
           ,[ModifiedBy]
           ,[ModifiedOn])
select [UID]
           ,[GroupUID]
           ,[TicketInfoUID]
           ,[Status]
           ,[Description]
           ,[CreatedBy]
           ,[CreatedOn]
           ,[ModifiedBy]
           ,[ModifiedOn] from @DataList ;

end

