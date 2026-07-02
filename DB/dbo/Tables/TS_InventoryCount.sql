CREATE TABLE [dbo].[TS_InventoryCount] (
    [UID]      UNIQUEIDENTIFIER NOT NULL,
    [barcode]  VARCHAR (100)    NULL,
    [SlotID]   VARCHAR (50)     NULL,
    [notinwms] BIT              NULL,
    CONSTRAINT [PK_TS_InventoryCount] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

