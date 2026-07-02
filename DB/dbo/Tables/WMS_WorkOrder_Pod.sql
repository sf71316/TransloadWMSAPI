CREATE TABLE [dbo].[WMS_WorkOrder_Pod] (
    [UID]                 UNIQUEIDENTIFIER NOT NULL,
    [ID]                  NVARCHAR (100)   NULL,
    [Name]                NVARCHAR (100)   NULL,
    [Type]                INT              NULL,
    [WorkOrderUID]        UNIQUEIDENTIFIER NULL,
    [ContainerType]       UNIQUEIDENTIFIER NULL,
    [OperationSuggestion] VARCHAR (500)    NULL,
    [PodUID]              UNIQUEIDENTIFIER NULL,
    [BarcodeUID]          UNIQUEIDENTIFIER NOT NULL,
    [StartDate]           DATETIME         NULL,
    [EndDate]             DATETIME         NULL,
    [Status]              INT              NOT NULL,
    [Volume]              DECIMAL (18, 4)  NULL,
    [Weight]              DECIMAL (18, 4)  NULL,
    [CreatedBy]           VARCHAR (50)     NULL,
    [CreatedOn]           DATETIME         CONSTRAINT [DF_WMS_WorkOrder_Pod_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]          VARCHAR (50)     NULL,
    [ModifiedOn]          DATETIME         CONSTRAINT [DF_WMS_WorkOrder_Pod_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_WorkOrder_Pod] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_WorkOrder_Pod_GetManifestStatus]
    ON [dbo].[WMS_WorkOrder_Pod]([WorkOrderUID] ASC, [Status] ASC)
    INCLUDE([UID]) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_WorkorderPod_TicketList]
    ON [dbo].[WMS_WorkOrder_Pod]([UID] ASC, [Status] ASC)
    INCLUDE([Type], [WorkOrderUID], [PodUID], [BarcodeUID]) WITH (FILLFACTOR = 80);

