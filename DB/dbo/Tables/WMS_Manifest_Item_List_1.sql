CREATE TABLE [dbo].[WMS_Manifest_Item_List] (
    [UID]         UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Manifest_Item_List_UID] DEFAULT (newid()) NOT NULL,
    [ID]          NVARCHAR (100)   NULL,
    [Name]        NVARCHAR (100)   NULL,
    [Type]        INT              NULL,
    [ManifestUID] UNIQUEIDENTIFIER NOT NULL,
    [ItemUID]     UNIQUEIDENTIFIER NOT NULL,
    [PackageUID]  UNIQUEIDENTIFIER NOT NULL,
    [PackageQty]  INT              NOT NULL,
    [Volume]      DECIMAL (18, 4)  NULL,
    [Weight]      DECIMAL (18, 4)  NULL,
    [Status]      INT              NOT NULL,
    [Description] NVARCHAR (1000)  NULL,
    [CreatedBy]   VARCHAR (50)     NULL,
    [CreatedOn]   DATETIME         CONSTRAINT [DF_WMS_Manifest_Item_List_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]  VARCHAR (50)     NULL,
    [ModifiedOn]  DATETIME         CONSTRAINT [DF_WMS_Manifest_Item_List_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_Manifest_Item_List] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_WMS_Manifest_Item_List_WMS_Manifest] FOREIGN KEY ([ManifestUID]) REFERENCES [dbo].[WMS_Manifest] ([UID]) NOT FOR REPLICATION
);


GO
ALTER TABLE [dbo].[WMS_Manifest_Item_List] NOCHECK CONSTRAINT [FK_WMS_Manifest_Item_List_WMS_Manifest];


GO
CREATE NONCLUSTERED INDEX [IX_WMS_Manifest_Item_List_CheckStatus]
    ON [dbo].[WMS_Manifest_Item_List]([ManifestUID] ASC, [Status] ASC)
    INCLUDE([PackageUID], [PackageQty]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);

