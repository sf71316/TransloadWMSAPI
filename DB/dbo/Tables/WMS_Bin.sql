CREATE TABLE [dbo].[WMS_Bin] (
    [UID]               UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Bin_UID] DEFAULT (newid()) NOT NULL,
    [ID]                NVARCHAR (100)   NULL,
    [Name]              NVARCHAR (100)   NULL,
    [Type]              INT              NOT NULL,
    [WarehouseUID]      UNIQUEIDENTIFIER NULL,
    [AreaUID]           UNIQUEIDENTIFIER NULL,
    [VolumeLimit]       DECIMAL (18, 4)  NULL,
    [WeightLimit]       DECIMAL (18, 4)  NULL,
    [AllocatedSequence] INT              NOT NULL,
    [StorageSequence]   INT              NOT NULL,
    [Status]            INT              NOT NULL,
    [Description]       NVARCHAR (1000)  NULL,
    [CreatedBy]         VARCHAR (50)     NULL,
    [CreatedOn]         DATETIME         CONSTRAINT [DF_WMS_Bin_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]        VARCHAR (50)     NULL,
    [ModifiedOn]        DATETIME         CONSTRAINT [DF_WMS_Bin_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_Bin] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_Bin_Search]
    ON [dbo].[WMS_Bin]([UID] ASC, [WarehouseUID] ASC, [AreaUID] ASC, [Status] ASC)
    INCLUDE([Name], [Type], [VolumeLimit], [WeightLimit], [AllocatedSequence], [StorageSequence]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);

