CREATE TABLE [dbo].[WMS_TicketInfo_Assignee_Relation] (
    [UID]           UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_TicketInfo_Assignee_Relation_UID] DEFAULT (newid()) NOT NULL,
    [GroupUID]      UNIQUEIDENTIFIER NULL,
    [TicketInfoUID] UNIQUEIDENTIFIER NULL,
    [Status]        INT              NOT NULL,
    [Description]   NVARCHAR (1000)  NULL,
    [CreatedBy]     VARCHAR (50)     NULL,
    [CreatedOn]     DATETIME         CONSTRAINT [DF_WMS_TicketInfo_Assignee_Relation_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]    VARCHAR (50)     NULL,
    [ModifiedOn]    DATETIME         CONSTRAINT [DF_WMS_TicketInfo_Assignee_Relation_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_TicketInfoAssigneeRealtion] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_TicketInfo_Assignee_Relation_Common]
    ON [dbo].[WMS_TicketInfo_Assignee_Relation]([TicketInfoUID] ASC, [Status] ASC) WITH (FILLFACTOR = 80);

