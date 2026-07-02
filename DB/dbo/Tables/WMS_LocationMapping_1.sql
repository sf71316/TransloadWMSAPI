CREATE TABLE [dbo].[WMS_LocationMapping] (
    [UID]          UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_LocationMapping_UID] DEFAULT (newid()) NOT NULL,
    [Name]         VARCHAR (20)     NOT NULL,
    [WarehouseUID] UNIQUEIDENTIFIER NOT NULL,
    [LocationID]   INT              NOT NULL,
    [WarehouseID]  INT              NOT NULL,
    CONSTRAINT [PK_WMS_LocationMapping] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

