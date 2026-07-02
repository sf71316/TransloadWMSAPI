CREATE TABLE [dbo].[WMS_Slot] (
    [UID]                  UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Slot_UID] DEFAULT (newid()) NOT NULL,
    [ID]                   NVARCHAR (100)   NULL,
    [Name]                 NVARCHAR (100)   NULL,
    [WarehouseUID]         UNIQUEIDENTIFIER NOT NULL,
    [AreaUID]              UNIQUEIDENTIFIER NULL,
    [BinUID]               UNIQUEIDENTIFIER NULL,
    [Type]                 INT              NULL,
    [IsDefaultLoadingZone] BIT              NOT NULL,
    [AllocatedSequence]    INT              NOT NULL,
    [StorageSequence]      INT              NOT NULL,
    [VolumeLimit]          DECIMAL (18, 4)  NULL,
    [WeightLimit]          DECIMAL (18, 4)  NULL,
    [Status]               INT              CONSTRAINT [DF_WMS_Slot_Status] DEFAULT ((100)) NOT NULL,
    [Description]          NVARCHAR (1000)  NULL,
    [CreatedBy]            VARCHAR (50)     NULL,
    [CreatedOn]            DATETIME         CONSTRAINT [DF_WMS_Slot_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]           VARCHAR (50)     NULL,
    [ModifiedOn]           DATETIME         CONSTRAINT [DF_WMS_Slot_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_Slot] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_Slot_AvailableInventoryList]
    ON [dbo].[WMS_Slot]([BinUID] ASC, [Status] DESC, [AreaUID] ASC, [WarehouseUID] ASC)
    INCLUDE([ID], [Name], [IsDefaultLoadingZone], [AllocatedSequence], [StorageSequence]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_Slot_Common]
    ON [dbo].[WMS_Slot]([UID] ASC, [WarehouseUID] ASC, [AreaUID] ASC, [Type] ASC, [Status] ASC)
    INCLUDE([BinUID], [ID], [Name], [IsDefaultLoadingZone]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_Slot_SlotUsage]
    ON [dbo].[WMS_Slot]([UID] ASC)
    INCLUDE([ID], [WarehouseUID], [AreaUID], [BinUID], [AllocatedSequence], [StorageSequence], [VolumeLimit], [WeightLimit], [Status]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);

