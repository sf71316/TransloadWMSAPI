CREATE TABLE [dbo].[WMS_Pod] (
    [UID]         UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Pod_UID] DEFAULT (newid()) NOT NULL,
    [ID]          NVARCHAR (100)   NULL,
    [Name]        NVARCHAR (100)   NULL,
    [Type]        INT              NULL,
    [IsPack]      BIT              NULL,
    [VolumeLimit] DECIMAL (18, 4)  NULL,
    [WeightLimit] DECIMAL (18, 4)  NULL,
    [Status]      INT              NOT NULL,
    [Description] NVARCHAR (1000)  NULL,
    [CreatedBy]   VARCHAR (50)     NULL,
    [CreatedOn]   DATETIME         CONSTRAINT [DF_WMS_Pod_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]  VARCHAR (50)     NULL,
    [ModifiedOn]  DATETIME         CONSTRAINT [DF_WMS_Pod_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_Pod] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_Pod_AvailableInventoryList]
    ON [dbo].[WMS_Pod]([UID] ASC, [Status] DESC)
    INCLUDE([ID], [Name], [Type], [IsPack], [VolumeLimit], [WeightLimit]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);

