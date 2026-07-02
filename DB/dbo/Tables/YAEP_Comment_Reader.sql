CREATE TABLE [dbo].[YAEP_Comment_Reader] (
    [UID]                 UNIQUEIDENTIFIER NOT NULL,
    [CommentUID]          UNIQUEIDENTIFIER NOT NULL,
    [CommentBelongToType] INT              NOT NULL,
    [CommentBelongToUID]  UNIQUEIDENTIFIER NOT NULL,
    [ReaderUID]           UNIQUEIDENTIFIER NOT NULL,
    [Status]              INT              CONSTRAINT [DF_YAEP_Comment_Reader_Status] DEFAULT ((1)) NULL,
    [CreatedBy]           NVARCHAR (50)    NULL,
    [CreatedOn]           DATETIME         CONSTRAINT [DF_YAEP_Comment_Reader_CreatedOn] DEFAULT (getdate()) NULL,
    [ModifiedBy]          NVARCHAR (50)    NULL,
    [ModifiedOn]          DATETIME         CONSTRAINT [DF_YAEP_Comment_Reader_ModifiedOn] DEFAULT (getdate()) NULL,
    CONSTRAINT [PK_YAEP_Comment_Reader] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_YAEP_Comment_Reader_YAEP_Comment] FOREIGN KEY ([CommentUID]) REFERENCES [dbo].[YAEP_Comment] ([UID]) ON DELETE CASCADE NOT FOR REPLICATION
);


GO
ALTER TABLE [dbo].[YAEP_Comment_Reader] NOCHECK CONSTRAINT [FK_YAEP_Comment_Reader_YAEP_Comment];


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'Reference UID', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Reader', @level2type = N'COLUMN', @level2name = N'CommentUID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'Reference Function Type', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Reader', @level2type = N'COLUMN', @level2name = N'CommentBelongToType';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'Reference Object UID', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Reader', @level2type = N'COLUMN', @level2name = N'CommentBelongToUID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'Who read the comment', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Reader', @level2type = N'COLUMN', @level2name = N'ReaderUID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'Status
0 : Delete
1 : Has Read', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Reader', @level2type = N'COLUMN', @level2name = N'Status';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Reader', @level2type = N'COLUMN', @level2name = N'CreatedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Reader', @level2type = N'COLUMN', @level2name = N'CreatedOn';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Reader', @level2type = N'COLUMN', @level2name = N'ModifiedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Reader', @level2type = N'COLUMN', @level2name = N'ModifiedOn';

