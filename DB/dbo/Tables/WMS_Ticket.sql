CREATE TABLE [dbo].[WMS_Ticket] (
    [UID]                  UNIQUEIDENTIFIER NOT NULL,
    [ID]                   NVARCHAR (100)   NULL,
    [Name]                 NVARCHAR (100)   NULL,
    [Type]                 INT              NULL,
    [ManifestType]         INT              NOT NULL,
    [TicketSequence]       BIGINT           NOT NULL,
    [WarehouseUID]         UNIQUEIDENTIFIER NOT NULL,
    [WorkOrderUID]         UNIQUEIDENTIFIER NOT NULL,
    [ServiceItemUID]       UNIQUEIDENTIFIER NOT NULL,
    [Status]               INT              NOT NULL,
    [Description]          NVARCHAR (1000)  NULL,
    [OperationInstruction] NVARCHAR (1000)  NULL,
    [OperationSuggestion]  NVARCHAR (1000)  NULL,
    [CreatedBy]            VARCHAR (50)     NULL,
    [CreatedOn]            DATETIME         CONSTRAINT [DF_WMS_Ticket_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]           VARCHAR (50)     NULL,
    [ModifiedOn]           DATETIME         CONSTRAINT [DF_WMS_Ticket_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_Ticket] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_Ticket_common]
    ON [dbo].[WMS_Ticket]([UID] ASC, [WorkOrderUID] ASC)
    INCLUDE([ID], [Name], [Type], [ManifestType], [TicketSequence], [ServiceItemUID], [Status], [Description], [OperationInstruction], [OperationSuggestion]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_Ticket_GetTicketList]
    ON [dbo].[WMS_Ticket]([WorkOrderUID] ASC)
    INCLUDE([UID], [ID], [Type], [TicketSequence], [Status], [OperationInstruction], [OperationSuggestion]) WITH (FILLFACTOR = 80);

