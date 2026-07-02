CREATE TABLE [dbo].[YAEP_Comment_Shortcut] (
    [CommentUID]  UNIQUEIDENTIFIER NOT NULL,
    [ReferToUID]  UNIQUEIDENTIFIER NOT NULL,
    [ReferToType] INT              NOT NULL,
    [Description] NVARCHAR (50)    NULL,
    [CreatedBy]   NVARCHAR (50)    NULL,
    [CreatedOn]   DATETIME         CONSTRAINT [DF_YAEP_Comment_Shortcut_CreatedOn] DEFAULT (getdate()) NULL,
    [ModifiedBy]  NVARCHAR (50)    NULL,
    [ModifiedOn]  DATETIME         CONSTRAINT [DF_YAEP_Comment_Shortcut_ModifiedOn] DEFAULT (getdate()) NULL,
    CONSTRAINT [PK_YAEP_Comment_Shortcut] PRIMARY KEY CLUSTERED ([CommentUID] ASC, [ReferToUID] ASC, [ReferToType] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_YAEP_Comment_Shortcut_YAEP_Comment] FOREIGN KEY ([CommentUID]) REFERENCES [dbo].[YAEP_Comment] ([UID]) ON DELETE CASCADE NOT FOR REPLICATION
);


GO
ALTER TABLE [dbo].[YAEP_Comment_Shortcut] NOCHECK CONSTRAINT [FK_YAEP_Comment_Shortcut_YAEP_Comment];

