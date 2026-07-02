CREATE TABLE [dbo].[YAEP_Package_UOM] (
    [UID]        UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Package_UOM_UID] DEFAULT (newid()) NOT NULL,
    [ID]         NVARCHAR (100)   NOT NULL,
    [Name]       NVARCHAR (100)   NOT NULL,
    [Type]       INT              CONSTRAINT [DF_YAEP_Package_UOM_Type] DEFAULT ((1)) NOT NULL,
    [Status]     INT              CONSTRAINT [DF_YAEP_Package_UOM_Status] DEFAULT ((1)) NOT NULL,
    [CreatedBy]  VARCHAR (50)     NULL,
    [CreatedOn]  DATETIME         CONSTRAINT [DF_YAEP_Package_UOM_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy] VARCHAR (50)     NULL,
    [ModifiedOn] DATETIME         CONSTRAINT [DF_YAEP_Package_UOM_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_Package_UOM] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_YAEP_Package_UOM_Common]
    ON [dbo].[YAEP_Package_UOM]([ID] ASC)
    INCLUDE([UID], [Name], [Type], [Status]) WITH (FILLFACTOR = 80);

