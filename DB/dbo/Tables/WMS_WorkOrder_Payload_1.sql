CREATE TABLE [dbo].[WMS_WorkOrder_Payload] (
    [UID]                UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_WorkOrder_Payload_UID] DEFAULT (newid()) NOT NULL,
    [ID]                 NVARCHAR (100)   NULL,
    [Name]               NVARCHAR (100)   NULL,
    [Type]               INT              NOT NULL,
    [WorkOrderUID]       UNIQUEIDENTIFIER NOT NULL,
    [WorkOrderPodUID]    UNIQUEIDENTIFIER NOT NULL,
    [PayloadUID]         UNIQUEIDENTIFIER NOT NULL,
    [ItemUID]            UNIQUEIDENTIFIER NOT NULL,
    [ItemGroupUID]       UNIQUEIDENTIFIER NULL,
    [ShtGroupUID]        UNIQUEIDENTIFIER NULL,
    [SlotUID]            UNIQUEIDENTIFIER NULL,
    [PackageUID]         UNIQUEIDENTIFIER NOT NULL,
    [LoadingZoneSlotUID] UNIQUEIDENTIFIER NOT NULL,
    [VesselManifestUID]  UNIQUEIDENTIFIER NOT NULL,
    [PayloadPackageUID]  UNIQUEIDENTIFIER NOT NULL,
    [TargetSlotUID]      UNIQUEIDENTIFIER NULL,
    [SeparateByUID]      UNIQUEIDENTIFIER NULL,
    [Qty]                INT              NOT NULL,
    [Status]             INT              NOT NULL,
    [Volume]             DECIMAL (18, 4)  NULL,
    [Weight]             DECIMAL (18, 4)  NULL,
    [CreatedBy]          VARCHAR (50)     NULL,
    [CreatedOn]          DATETIME         CONSTRAINT [DF_WMS_WorkOrder_Payload_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]         VARCHAR (50)     NULL,
    [ModifiedOn]         DATETIME         CONSTRAINT [DF_WMS_WorkOrder_Payload_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_WorkOrder_Payload] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_WorkorderPayload_Common]
    ON [dbo].[WMS_WorkOrder_Payload]([WorkOrderUID] ASC, [WorkOrderPodUID] ASC, [Status] ASC)
    INCLUDE([UID], [ID], [Name], [VesselManifestUID], [PayloadPackageUID], [TargetSlotUID], [Qty], [Volume], [Weight], [Type], [PayloadUID], [ItemUID], [SlotUID], [PackageUID], [LoadingZoneSlotUID]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WorkOrderPayload]
    ON [dbo].[WMS_WorkOrder_Payload]([Status] DESC, [SlotUID] ASC)
    INCLUDE([Volume], [Weight]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_WorkOrder_Payload_Replicate]
    ON [dbo].[WMS_WorkOrder_Payload]([WorkOrderPodUID] ASC, [Status] ASC)
    INCLUDE([UID], [ItemUID], [SlotUID], [PackageUID], [Qty]) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WorkOrderPayload_TicketList]
    ON [dbo].[WMS_WorkOrder_Payload]([UID] ASC)
    INCLUDE([ID], [Name], [Type], [WorkOrderUID], [WorkOrderPodUID], [PayloadUID], [ItemUID], [ItemGroupUID], [ShtGroupUID], [SlotUID], [PackageUID], [LoadingZoneSlotUID], [VesselManifestUID], [PayloadPackageUID], [TargetSlotUID], [SeparateByUID], [Qty], [Status], [Volume], [Weight], [CreatedOn], [ModifiedOn]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WorkOrder_Payload_TransactionLog]
    ON [dbo].[WMS_WorkOrder_Payload]([Status] ASC)
    INCLUDE([WorkOrderUID], [PayloadUID]) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_WorkOrder_Payload_onhand]
    ON [dbo].[WMS_WorkOrder_Payload]([Status] ASC)
    INCLUDE([WorkOrderUID], [SlotUID], [Volume], [Weight]) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_WorkOrder_Payload_VesselManifestUID]
    ON [dbo].[WMS_WorkOrder_Payload]([VesselManifestUID] ASC) WITH (FILLFACTOR = 80);

