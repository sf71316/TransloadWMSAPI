CREATE TABLE [dbo].[WMS_PayLoad] (
    [UID]                UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_PayLoad_UID] DEFAULT (newid()) NOT NULL,
    [ID]                 NVARCHAR (100)   NULL,
    [Name]               NVARCHAR (100)   NULL,
    [Type]               INT              NULL,
    [PODUID]             UNIQUEIDENTIFIER NOT NULL,
    [SlotUID]            UNIQUEIDENTIFIER NOT NULL,
    [VesselUID]          UNIQUEIDENTIFIER NOT NULL,
    [ItemUID]            UNIQUEIDENTIFIER NOT NULL,
    [Quantity]           INT              NOT NULL,
    [OriginalPayloadUID] UNIQUEIDENTIFIER NULL,
    [PackageUID]         UNIQUEIDENTIFIER NULL,
    [VolumeLimit]        DECIMAL (18, 4)  NULL,
    [WeightLimit]        DECIMAL (18, 4)  NULL,
    [Status]             INT              NOT NULL,
    [Description]        NVARCHAR (1000)  NULL,
    [CreatedBy]          VARCHAR (50)     NULL,
    [CreatedOn]          DATETIME         CONSTRAINT [DF_WMS_PayLoad_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]         VARCHAR (50)     NULL,
    [ModifiedOn]         DATETIME         CONSTRAINT [DF_WMS_PayLoad_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_PayLoad] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_WMS_PayLoad_WMS_Slot] FOREIGN KEY ([SlotUID]) REFERENCES [dbo].[WMS_Slot] ([UID])
);


GO
CREATE UNIQUE NONCLUSTERED INDEX [IX_Payload_Common]
    ON [dbo].[WMS_PayLoad]([UID] ASC, [Status] DESC)
    INCLUDE([ID], [Name], [Type], [PODUID], [SlotUID], [VesselUID], [ItemUID], [Quantity], [OriginalPayloadUID], [PackageUID], [VolumeLimit], [WeightLimit], [Description]) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_Payload_SlotUsage]
    ON [dbo].[WMS_PayLoad]([UID] ASC, [Type] ASC)
    INCLUDE([ID], [Name], [PODUID], [SlotUID], [VesselUID], [ItemUID], [Quantity], [OriginalPayloadUID], [PackageUID], [VolumeLimit], [WeightLimit], [Status]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_Payload_Recovery]
    ON [dbo].[WMS_PayLoad]([UID] ASC)
    INCLUDE([ID], [Name], [Type], [PODUID], [SlotUID], [VesselUID], [ItemUID], [Quantity], [OriginalPayloadUID], [PackageUID], [VolumeLimit], [WeightLimit], [Status], [Description], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn]) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_PayLoad_Onhand]
    ON [dbo].[WMS_PayLoad]([Type] ASC, [ItemUID] ASC, [Status] ASC, [Quantity] ASC)
    INCLUDE([UID], [ID], [Name], [PODUID], [SlotUID], [VesselUID], [PackageUID], [VolumeLimit], [WeightLimit], [Description]) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_Payload_Onhand_2]
    ON [dbo].[WMS_PayLoad]([Status] ASC, [Type] ASC)
    INCLUDE([SlotUID], [VolumeLimit], [WeightLimit]) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_PayLoad_Slot]
    ON [dbo].[WMS_PayLoad]([SlotUID] ASC, [Status] ASC)
    INCLUDE([ItemUID]) WITH (FILLFACTOR = 80);

