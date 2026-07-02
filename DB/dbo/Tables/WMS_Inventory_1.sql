CREATE TABLE [dbo].[WMS_Inventory] (
    [UID]          UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Inventory_UID] DEFAULT (newid()) NOT NULL,
    [SlotUID]      UNIQUEIDENTIFIER NOT NULL,
    [PackageUID]   UNIQUEIDENTIFIER NOT NULL,
    [WarehouseUID] UNIQUEIDENTIFIER NOT NULL,
    [Type]         INT              NOT NULL,
    [Status]       INT              NOT NULL,
    [ItemUID]      UNIQUEIDENTIFIER NOT NULL,
    [Qty]          INT              NOT NULL,
    [CreatedBy]    VARCHAR (50)     NULL,
    [CreatedOn]    DATETIME         CONSTRAINT [DF_WMS_Inventory_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]   VARCHAR (50)     NULL,
    [ModifiedOn]   DATETIME         CONSTRAINT [DF_WMS_Inventory_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_Inventory] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_Inventory_Common]
    ON [dbo].[WMS_Inventory]([WarehouseUID] ASC, [SlotUID] ASC, [ItemUID] ASC, [Status] ASC)
    INCLUDE([PackageUID], [Type], [Qty]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_Inventory_Slotuid_Status]
    ON [dbo].[WMS_Inventory]([SlotUID] ASC, [Status] ASC)
    INCLUDE([PackageUID], [Type], [ItemUID], [Qty]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_Inventory_Item]
    ON [dbo].[WMS_Inventory]([ItemUID] ASC, [Status] ASC)
    INCLUDE([SlotUID], [PackageUID], [Type], [Qty]) WITH (FILLFACTOR = 80);

