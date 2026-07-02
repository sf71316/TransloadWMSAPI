CREATE TABLE [dbo].[WMS_Vessel_Manifest] (
    [UID]             UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Vessel_Manifest_UID] DEFAULT (newid()) NOT NULL,
    [ID]              NVARCHAR (100)   NULL,
    [Name]            NVARCHAR (100)   NULL,
    [Type]            INT              NULL,
    [RefNo]           NVARCHAR (100)   NULL,
    [BolUID]          UNIQUEIDENTIFIER NOT NULL,
    [ManifestItemUID] UNIQUEIDENTIFIER NOT NULL,
    [PartyUID]        UNIQUEIDENTIFIER NOT NULL,
    [VesselUID]       UNIQUEIDENTIFIER NOT NULL,
    [ItemUID]         UNIQUEIDENTIFIER NOT NULL,
    [PackageUID]      UNIQUEIDENTIFIER NOT NULL,
    [Volume]          DECIMAL (18, 4)  NOT NULL,
    [Weight]          DECIMAL (18, 4)  NOT NULL,
    [Qty]             INT              NOT NULL,
    [Status]          INT              NOT NULL,
    [Description]     NVARCHAR (1000)  NULL,
    [CreatedBy]       VARCHAR (50)     NULL,
    [CreatedOn]       DATETIME         CONSTRAINT [DF_WMS_Vessel_Manifest_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]      VARCHAR (50)     NULL,
    [ModifiedOn]      DATETIME         CONSTRAINT [DF_WMS_Vessel_Manifest_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_VesselManifestList] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_WMS_Vessel_Manifest_WMS_Manifest_Item_List] FOREIGN KEY ([ManifestItemUID]) REFERENCES [dbo].[WMS_Manifest_Item_List] ([UID]) NOT FOR REPLICATION,
    CONSTRAINT [FK_WMS_Vessel_Manifest_WMS_Vessel] FOREIGN KEY ([VesselUID]) REFERENCES [dbo].[WMS_Vessel] ([UID]) NOT FOR REPLICATION
);


GO
ALTER TABLE [dbo].[WMS_Vessel_Manifest] NOCHECK CONSTRAINT [FK_WMS_Vessel_Manifest_WMS_Manifest_Item_List];


GO
ALTER TABLE [dbo].[WMS_Vessel_Manifest] NOCHECK CONSTRAINT [FK_WMS_Vessel_Manifest_WMS_Vessel];


GO
CREATE NONCLUSTERED INDEX [IX_VesselManifest_AvailableInventoryList]
    ON [dbo].[WMS_Vessel_Manifest]([VesselUID] ASC, [Status] DESC, [UID] ASC, [ManifestItemUID] ASC)
    INCLUDE([Name], [RefNo], [PartyUID], [ItemUID], [PackageUID], [Volume], [Weight], [Qty]) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_Vessel_Manifest_CheckStatus]
    ON [dbo].[WMS_Vessel_Manifest]([ManifestItemUID] ASC, [Status] ASC)
    INCLUDE([VesselUID], [ItemUID], [PackageUID], [Qty]) WITH (FILLFACTOR = 80);

