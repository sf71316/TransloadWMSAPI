CREATE TABLE [dbo].[YAEP_Package_Version_20211116_FixSerialNumber] (
    [UID]          UNIQUEIDENTIFIER DEFAULT (newid()) NOT NULL,
    [ItemUID]      UNIQUEIDENTIFIER NOT NULL,
    [VersionId]    NVARCHAR (100)   NOT NULL,
    [Status]       INT              DEFAULT ((1)) NOT NULL,
    [SerialNumber] BIGINT           NOT NULL,
    [CreatedBy]    VARCHAR (50)     NULL,
    [CreatedOn]    DATETIME         DEFAULT (getutcdate()) NULL,
    [ModifiedBy]   VARCHAR (50)     NULL,
    [ModifiedOn]   DATETIME         DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_Package_Version_copy1] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_YAEP_Package_Version_Common_copy1]
    ON [dbo].[YAEP_Package_Version_20211116_FixSerialNumber]([UID] ASC)
    INCLUDE([ItemUID], [VersionId], [Status], [SerialNumber], [CreatedOn], [ModifiedOn]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);

