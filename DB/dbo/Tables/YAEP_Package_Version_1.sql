CREATE TABLE [dbo].[YAEP_Package_Version] (
    [UID]          UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Package_Version_UID] DEFAULT (newid()) NOT NULL,
    [ItemUID]      UNIQUEIDENTIFIER NOT NULL,
    [VersionId]    NVARCHAR (100)   NOT NULL,
    [Status]       INT              CONSTRAINT [DF_YAEP_Package_Version_Status] DEFAULT ((1)) NOT NULL,
    [SerialNumber] BIGINT           NOT NULL,
    [CreatedBy]    VARCHAR (50)     NULL,
    [CreatedOn]    DATETIME         CONSTRAINT [DF_YAEP_Package_Version_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]   VARCHAR (50)     NULL,
    [ModifiedOn]   DATETIME         CONSTRAINT [DF_YAEP_Package_Version_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_Package_Version] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_YAEP_Package_Version_Common]
    ON [dbo].[YAEP_Package_Version]([UID] ASC)
    INCLUDE([ItemUID], [VersionId], [Status], [SerialNumber], [CreatedOn], [ModifiedOn]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);

