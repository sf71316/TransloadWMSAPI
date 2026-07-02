CREATE TABLE [dbo].[WMS_Area] (
    [UID]               UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Area_UID] DEFAULT (newid()) NOT NULL,
    [ID]                NVARCHAR (100)   NULL,
    [Name]              NVARCHAR (100)   NULL,
    [Type]              INT              NOT NULL,
    [ImageUID]          UNIQUEIDENTIFIER NULL,
    [WarehouseUID]      UNIQUEIDENTIFIER NULL,
    [AllocatedSequence] INT              NOT NULL,
    [StorageSequence]   INT              NOT NULL,
    [VolumeLimit]       DECIMAL (18, 4)  NULL,
    [WeightLimit]       DECIMAL (18, 4)  NULL,
    [Status]            INT              NOT NULL,
    [Description]       NVARCHAR (1000)  NULL,
    [CreatedBy]         VARCHAR (50)     NULL,
    [CreatedOn]         DATETIME         CONSTRAINT [DF_WMS_Area_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]        VARCHAR (50)     NULL,
    [ModifiedOn]        DATETIME         CONSTRAINT [DF_WMS_Area_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_Area] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_Area_Search]
    ON [dbo].[WMS_Area]([UID] ASC, [WarehouseUID] ASC, [Status] ASC)
    INCLUDE([ID], [Name], [AllocatedSequence], [StorageSequence], [VolumeLimit], [WeightLimit]) WITH (FILLFACTOR = 80);

