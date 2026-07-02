CREATE TABLE [dbo].[YAEP_Package] (
    [UID]           UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Package_UID] DEFAULT (newid()) NOT NULL,
    [ParentUID]     UNIQUEIDENTIFIER NULL,
    [ItemUID]       UNIQUEIDENTIFIER NOT NULL,
    [ID]            NVARCHAR (100)   NOT NULL,
    [Name]          NVARCHAR (100)   NOT NULL,
    [Type]          INT              CONSTRAINT [DF_YAEP_Package_Type] DEFAULT ((0)) NOT NULL,
    [Status]        INT              CONSTRAINT [DF_YAEP_Package_Status] DEFAULT ((1)) NOT NULL,
    [VersionUID]    UNIQUEIDENTIFIER NOT NULL,
    [UOM]           UNIQUEIDENTIFIER NOT NULL,
    [Quantity]      INT              CONSTRAINT [DF_YAEP_Package_Quantity] DEFAULT ((1)) NOT NULL,
    [Width]         DECIMAL (10, 4)  CONSTRAINT [DF_YAEP_Package_Width] DEFAULT ((0)) NOT NULL,
    [Height]        DECIMAL (10, 4)  CONSTRAINT [DF_YAEP_Package_Height] DEFAULT ((0)) NOT NULL,
    [Length]        DECIMAL (10, 4)  CONSTRAINT [DF_YAEP_Package_Length] DEFAULT ((0)) NOT NULL,
    [GrossWeight]   DECIMAL (10, 4)  CONSTRAINT [DF_YAEP_Package_GrossWeight] DEFAULT ((0)) NULL,
    [WidthCM]       DECIMAL (10, 4)  NULL,
    [HeightCM]      DECIMAL (10, 4)  NULL,
    [LengthCM]      DECIMAL (10, 4)  NULL,
    [GrossWeightKG] DECIMAL (10, 4)  NULL,
    [ImageUID]      UNIQUEIDENTIFIER NULL,
    [SCC14]         VARCHAR (50)     NULL,
    [PUOM]          VARCHAR (100)    NULL,
    [CreatedBy]     VARCHAR (50)     NULL,
    [CreatedOn]     DATETIME         CONSTRAINT [DF_YAEP_Package_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]    VARCHAR (50)     NULL,
    [ModifiedOn]    DATETIME         CONSTRAINT [DF_YAEP_Package_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_Package] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_YAEP_Package_YAEP_Package_UOM] FOREIGN KEY ([UOM]) REFERENCES [dbo].[YAEP_Package_UOM] ([UID]) NOT FOR REPLICATION,
    CONSTRAINT [FK_YAEP_Package_YAEP_Package_Version] FOREIGN KEY ([VersionUID]) REFERENCES [dbo].[YAEP_Package_Version] ([UID]) ON DELETE CASCADE NOT FOR REPLICATION
);


GO
ALTER TABLE [dbo].[YAEP_Package] NOCHECK CONSTRAINT [FK_YAEP_Package_YAEP_Package_UOM];




GO
ALTER TABLE [dbo].[YAEP_Package] NOCHECK CONSTRAINT [FK_YAEP_Package_YAEP_Package_UOM];


GO
CREATE NONCLUSTERED INDEX [IX_YAEP_Package_Common]
    ON [dbo].[YAEP_Package]([UID] ASC, [VersionUID] ASC)
    INCLUDE([ItemUID], [ParentUID], [ID], [Name], [Type], [Status], [UOM], [Quantity], [Width], [Height], [Length], [GrossWeight], [WidthCM], [HeightCM], [LengthCM], [GrossWeightKG], [SCC14], [PUOM]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_YAEP_Package_VersionUID]
    ON [dbo].[YAEP_Package]([VersionUID] ASC, [UOM] ASC, [Status] ASC)
    INCLUDE([UID]) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_YAEP_Package_VersionUID_Status]
    ON [dbo].[YAEP_Package]([VersionUID] ASC, [Status] ASC) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_YAEP_Package_Verionuid]
    ON [dbo].[YAEP_Package]([UID] ASC, [VersionUID] ASC) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_YAEP_Package_ItemUID_Status]
    ON [dbo].[YAEP_Package]([ItemUID] ASC, [Status] ASC) WITH (FILLFACTOR = 80);

