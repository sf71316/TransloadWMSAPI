CREATE TABLE [dbo].[YAEP_Comment_Centralized] (
    [UID]        UNIQUEIDENTIFIER NOT NULL,
    [OwnerUID]   UNIQUEIDENTIFIER NOT NULL,
    [ParentUID]  UNIQUEIDENTIFIER NULL,
    [Topic]      NVARCHAR (100)   NOT NULL,
    [Body]       NTEXT            NULL,
    [Status]     INT              CONSTRAINT [DF_YAEP_Comment_Centralized_Status] DEFAULT ((1)) NOT NULL,
    [Remark]     NVARCHAR (50)    NULL,
    [ID]         NVARCHAR (50)    NULL,
    [Type]       INT              NULL,
    [CreatedBy]  NVARCHAR (50)    NULL,
    [CreatedOn]  DATETIME         CONSTRAINT [DF_YAEP_Comment_Centralized_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy] NVARCHAR (50)    NULL,
    [ModifiedOn] DATETIME         CONSTRAINT [DF_YAEP_Comment_Centralized_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_Comment_Centralized] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_YAEP_Comment_Centralized_YAEP_Comment_Centralized] FOREIGN KEY ([ParentUID]) REFERENCES [dbo].[YAEP_Comment_Centralized] ([UID]) NOT FOR REPLICATION
);


GO
ALTER TABLE [dbo].[YAEP_Comment_Centralized] NOCHECK CONSTRAINT [FK_YAEP_Comment_Centralized_YAEP_Comment_Centralized];


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'擁有者識別碼 (建立者)', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Centralized', @level2type = N'COLUMN', @level2name = N'OwnerUID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'資料狀態：
Deleted = 0,
Active = 1 (Default) ', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Centralized', @level2type = N'COLUMN', @level2name = N'Status';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Centralized', @level2type = N'COLUMN', @level2name = N'Remark';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Centralized', @level2type = N'COLUMN', @level2name = N'CreatedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Centralized', @level2type = N'COLUMN', @level2name = N'CreatedOn';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Centralized', @level2type = N'COLUMN', @level2name = N'ModifiedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment_Centralized', @level2type = N'COLUMN', @level2name = N'ModifiedOn';

