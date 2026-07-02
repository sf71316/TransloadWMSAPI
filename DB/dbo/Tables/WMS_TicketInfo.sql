CREATE TABLE [dbo].[WMS_TicketInfo] (
    [UID]                  UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_TicketInfo_UID] DEFAULT (newid()) NOT NULL,
    [TicketUID]            UNIQUEIDENTIFIER NULL,
    [ID]                   NVARCHAR (100)   NULL,
    [Name]                 NVARCHAR (100)   NULL,
    [Type]                 INT              NOT NULL,
    [WorkOrderPodUID]      UNIQUEIDENTIFIER NULL,
    [WorkOrderPayloadUID]  UNIQUEIDENTIFIER NULL,
    [EstQty]               INT              NOT NULL,
    [ActQty]               INT              NOT NULL,
    [ShtQty]               INT              NOT NULL,
    [SavQty]               INT              NOT NULL,
    [Status]               INT              NOT NULL,
    [Description]          NVARCHAR (1000)  NULL,
    [OperationInstruction] NVARCHAR (1000)  NULL,
    [OperationSuggestion]  NVARCHAR (1000)  NULL,
    [CreatedBy]            VARCHAR (50)     NULL,
    [CreatedOn]            DATETIME         CONSTRAINT [DF_WMS_TicketInfo_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]           VARCHAR (50)     NULL,
    [ModifiedOn]           DATETIME         CONSTRAINT [DF_WMS_TicketInfo_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_TicketInfo] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_TicketInfo_InboundQuery]
    ON [dbo].[WMS_TicketInfo]([TicketUID] ASC, [Status] DESC)
    INCLUDE([Type], [WorkOrderPodUID], [WorkOrderPayloadUID]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_TicketInfo_ManifestStatusCollection_WorkderPayload]
    ON [dbo].[WMS_TicketInfo]([WorkOrderPayloadUID] ASC, [Status] ASC)
    INCLUDE([UID], [TicketUID]) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_TicketInfo_ManifestStatusCollection_WorkOrderPod]
    ON [dbo].[WMS_TicketInfo]([WorkOrderPodUID] ASC, [Status] ASC)
    INCLUDE([UID], [TicketUID]) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_TicketInfo_Common_WorkorderPayload]
    ON [dbo].[WMS_TicketInfo]([WorkOrderPayloadUID] ASC)
    INCLUDE([UID], [ID], [Name], [Type], [EstQty], [ActQty], [ShtQty], [SavQty], [Status], [Description], [OperationInstruction], [OperationSuggestion], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn], [TicketUID], [WorkOrderPodUID]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_TicketInfo_Common_WorkorderPod]
    ON [dbo].[WMS_TicketInfo]([WorkOrderPodUID] ASC)
    INCLUDE([UID], [TicketUID], [ID], [Name], [Type], [WorkOrderPayloadUID], [EstQty], [ActQty], [ShtQty], [SavQty], [Status], [Description], [OperationInstruction], [OperationSuggestion], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);

