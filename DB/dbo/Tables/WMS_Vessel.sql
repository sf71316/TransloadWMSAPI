CREATE TABLE [dbo].[WMS_Vessel] (
    [UID]         UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Vessel_UID] DEFAULT (newid()) NOT NULL,
    [ID]          NVARCHAR (100)   NULL,
    [Name]        NVARCHAR (100)   NULL,
    [Type]        INT              NULL,
    [RefNo]       NVARCHAR (100)   NULL,
    [BolUID]      UNIQUEIDENTIFIER NOT NULL,
    [Status]      INT              NOT NULL,
    [SealNo]        NVARCHAR (100)   NULL,
    [ContainerSize] INT              NULL,
    [LoadingType]   INT              NULL,
    [StackableType] INT              NULL,
    [ArrivalDate]   DATETIME         NULL,
    [Description] NVARCHAR (1000)  NULL,
    [CreatedBy]   VARCHAR (50)     NULL,
    [CreatedOn]   DATETIME         CONSTRAINT [DF_WMS_Vessel_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]  VARCHAR (50)     NULL,
    [ModifiedOn]  DATETIME         CONSTRAINT [DF_WMS_Vessel_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_Vessel] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_WMS_Vessel_WMS_BOL] FOREIGN KEY ([BolUID]) REFERENCES [dbo].[WMS_BOL] ([UID]) NOT FOR REPLICATION
);


GO
CREATE NONCLUSTERED INDEX [IX_Vessel_Common]
    ON [dbo].[WMS_Vessel]([UID] ASC, [Status] DESC)
    INCLUDE([ID], [Name], [Type], [BolUID], [Description]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_Vessel_GetManifestStatus]
    ON [dbo].[WMS_Vessel]([BolUID] ASC, [Status] ASC)
    INCLUDE([UID]) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_Vessel_Onhand]
    ON [dbo].[WMS_Vessel]([UID] ASC)
    INCLUDE([RefNo], [Status]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);

