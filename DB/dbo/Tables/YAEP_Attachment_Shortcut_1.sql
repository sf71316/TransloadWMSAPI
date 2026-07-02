CREATE TABLE [dbo].[YAEP_Attachment_Shortcut] (
    [UID]           UNIQUEIDENTIFIER NOT NULL,
    [Name]          VARCHAR (50)     NULL,
    [AttachmentUID] UNIQUEIDENTIFIER NOT NULL,
    [FolderUID]     UNIQUEIDENTIFIER NOT NULL,
    [CreatedBy]     VARCHAR (50)     NULL,
    [CreatedOn]     DATETIME         CONSTRAINT [DF_YAEP_Attachment_Shortcut_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]    VARCHAR (50)     NULL,
    [ModifiedOn]    DATETIME         CONSTRAINT [DF_YAEP_Attachment_Shortcut_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_Attachment_Shortcut] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

