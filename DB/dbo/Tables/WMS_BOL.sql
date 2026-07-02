CREATE TABLE [dbo].[WMS_BOL] (
    [UID]             UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_BOL_UID] DEFAULT (newid()) NOT NULL,
    [ID]              NVARCHAR (100)   NULL,
    [Name]            NVARCHAR (100)   NULL,
    [Type]            INT              NULL,
    [RefNo]           NVARCHAR (1000)  NULL,
    [ManifestUID]     UNIQUEIDENTIFIER NOT NULL,
    [ShipViaUID]      UNIQUEIDENTIFIER NOT NULL,
    [ShipMethodUID]   UNIQUEIDENTIFIER NOT NULL,
    [Phone]           NVARCHAR (100)   NULL,
    [Contact]         NVARCHAR (300)   NULL,
    [ShipToZip]       NVARCHAR (100)   NULL,
    [ShipToAddress]   NVARCHAR (300)   NULL,
    [ShipToCity]      NVARCHAR (300)   NULL,
    [ShipToState]     NVARCHAR (300)   NULL,
    [ShipToCountry]   NVARCHAR (100)   NULL,
    [ShipFromZip]     NVARCHAR (100)   NULL,
    [ShipFromAddress] NVARCHAR (300)   NULL,
    [ShipFromCity]    NVARCHAR (300)   NULL,
    [ShipFromState]   NVARCHAR (300)   NULL,
    [ShipFromCountry] NVARCHAR (100)   NULL,
    [DeliveryDate]    DATETIME         NULL,
    [ETA]             DATETIME         NULL,
    [RevETA]          DATETIME         NULL,
    [Status]          INT              NOT NULL,
    [Description]     NVARCHAR (1000)  NULL,
    [CreatedBy]       VARCHAR (50)     NULL,
    [CreatedOn]       DATETIME         CONSTRAINT [DF_WMS_BOL_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]      VARCHAR (50)     NULL,
    [ModifiedOn]      DATETIME         CONSTRAINT [DF_WMS_BOL_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_BOL] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_WMS_BOL_WMS_Manifest] FOREIGN KEY ([ManifestUID]) REFERENCES [dbo].[WMS_Manifest] ([UID]) NOT FOR REPLICATION
);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_BOL_GetManifestStatus]
    ON [dbo].[WMS_BOL]([Status] ASC)
    INCLUDE([UID], [ManifestUID]) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_BOL_Onhand]
    ON [dbo].[WMS_BOL]([Status] DESC, [UID] ASC)
    INCLUDE([RefNo]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_BOL_ManifestUID]
    ON [dbo].[WMS_BOL]([ManifestUID] ASC, [Status] ASC)
    INCLUDE([UID]) WITH (FILLFACTOR = 80);

