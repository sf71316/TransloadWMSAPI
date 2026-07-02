CREATE TABLE [dbo].[WMS_Manifest] (
    [UID]          UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Manifest_UID] DEFAULT (newid()) NOT NULL,
    [ID]           NVARCHAR (100)   NULL,
    [Name]         NVARCHAR (100)   NULL,
    [Type]         INT              NULL,
    [WarehouseUID] UNIQUEIDENTIFIER NULL,
    [PartyUID]     UNIQUEIDENTIFIER NULL,
    [RefNo]        NVARCHAR (100)   NULL,
    [Volume]       DECIMAL (18, 4)  NULL,
    [Weight]       DECIMAL (18, 4)  NULL,
    [Status]       INT              NOT NULL,
    [Description]  NVARCHAR (1000)  NULL,
    [CreatedBy]    VARCHAR (50)     NULL,
    [CreatedOn]    DATETIME         CONSTRAINT [DF_WMS_Manifest_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]   VARCHAR (50)     NULL,
    [ModifiedOn]   DATETIME         CONSTRAINT [DF_WMS_Manifest_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_Manifest] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_Manifest_Common]
    ON [dbo].[WMS_Manifest]([UID] ASC)
    INCLUDE([PartyUID], [WarehouseUID], [Name], [ID], [Type], [RefNo], [Volume], [Weight], [Description], [Status], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);

