CREATE TABLE [dbo].[WMS_Payload_TransactionLog] (
    [UID]                 UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Payload_TransactionLog_UID] DEFAULT (newid()) NOT NULL,
    [WarehouseUID]        UNIQUEIDENTIFIER NOT NULL,
    [WorkOrderPodUID]     UNIQUEIDENTIFIER NOT NULL,
    [WorkOrderPayloadUID] UNIQUEIDENTIFIER NOT NULL,
    [ItemUID]             UNIQUEIDENTIFIER NOT NULL,
    [PayloadUID]          UNIQUEIDENTIFIER NOT NULL,
    [QtyBeforeTX]         INT              NOT NULL,
    [QtyAfterTX]          INT              NOT NULL,
    [OriginalPackage]     UNIQUEIDENTIFIER NULL,
    [OriginalSlotUID]     UNIQUEIDENTIFIER NULL,
    [TargetSlotUID]       UNIQUEIDENTIFIER NULL,
    [TargetPackage]       UNIQUEIDENTIFIER NULL,
    [TicketInfoUID]       UNIQUEIDENTIFIER NULL,
    [Type]                INT              NULL,
    [Status]              INT              NOT NULL,
    [Description]         NVARCHAR (1000)  NULL,
    [CreatedBy]           VARCHAR (50)     NULL,
    [CreatedOn]           DATETIME         CONSTRAINT [DF_WMS_Payload_TXLog_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]          VARCHAR (50)     NULL,
    [ModifiedOn]          DATETIME         CONSTRAINT [DF_WMS_Payload_TXLog_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_Payload_TXLog] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_Payload_TransactionLog_Common]
    ON [dbo].[WMS_Payload_TransactionLog]([Status] DESC, [WarehouseUID] ASC, [PayloadUID] ASC, [OriginalSlotUID] ASC, [TargetSlotUID] ASC)
    INCLUDE([UID], [WorkOrderPodUID], [Type], [Description], [WorkOrderPayloadUID], [ItemUID], [QtyBeforeTX], [QtyAfterTX], [OriginalPackage], [TargetPackage]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_Payload_TransactionLog]
    ON [dbo].[WMS_Payload_TransactionLog]([WarehouseUID] ASC, [TargetSlotUID] ASC, [Status] ASC)
    INCLUDE([UID], [WorkOrderPodUID], [WorkOrderPayloadUID], [ItemUID], [PayloadUID], [QtyBeforeTX], [QtyAfterTX], [OriginalPackage], [OriginalSlotUID], [TargetPackage], [TicketInfoUID], [Type], [Description], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn]) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_Payload_TransactionLog_General]
    ON [dbo].[WMS_Payload_TransactionLog]([WarehouseUID] ASC, [TargetSlotUID] ASC, [Status] ASC)
    INCLUDE([UID], [WorkOrderPodUID], [WorkOrderPayloadUID], [ItemUID], [PayloadUID], [QtyBeforeTX], [QtyAfterTX], [OriginalPackage], [OriginalSlotUID], [TargetPackage], [TicketInfoUID], [Type], [Description], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn]) WITH (FILLFACTOR = 80);

