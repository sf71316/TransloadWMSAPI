CREATE TABLE [dbo].[YAEP_Comment] (
    [UID]          UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Comment_UID] DEFAULT (newid()) NOT NULL,
    [ParentUID]    UNIQUEIDENTIFIER NULL,
    [BelongToUID]  UNIQUEIDENTIFIER NOT NULL,
    [BelongToType] INT              NOT NULL,
    [Subject]      NVARCHAR (100)   NOT NULL,
    [Content]      NTEXT            NULL,
    [Remark]       NVARCHAR (50)    NULL,
    [IsPrint]      BIT              CONSTRAINT [DF_YAEP_Comment_IsPrint] DEFAULT ((0)) NULL,
    [UserUID]      UNIQUEIDENTIFIER NOT NULL,
    [GroupUID]     UNIQUEIDENTIFIER NOT NULL,
    [ResourceUID]  UNIQUEIDENTIFIER NULL,
    [Type]         INT              CONSTRAINT [DF_YAEP_Comment_Type] DEFAULT ((0)) NULL,
    [Status]       INT              CONSTRAINT [DF_YAEP_Comment_Status] DEFAULT ((1)) NULL,
    [CreatedBy]    NVARCHAR (50)    NULL,
    [CreatedOn]    DATETIME         CONSTRAINT [DF_YAEP_Comment_CreatedOn] DEFAULT (getdate()) NULL,
    [ModifiedBy]   NVARCHAR (50)    NULL,
    [ModifiedOn]   DATETIME         CONSTRAINT [DF_YAEP_Comment_ModifiedOn] DEFAULT (getdate()) NULL,
    CONSTRAINT [PK_YAEP_Comment] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_YAEP_Comment_YAEP_Comment] FOREIGN KEY ([ParentUID]) REFERENCES [dbo].[YAEP_Comment] ([UID]) NOT FOR REPLICATION
);


GO
ALTER TABLE [dbo].[YAEP_Comment] NOCHECK CONSTRAINT [FK_YAEP_Comment_YAEP_Comment];


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'識別編號', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment', @level2type = N'COLUMN', @level2name = N'UID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'對應物件之UID', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment', @level2type = N'COLUMN', @level2name = N'BelongToUID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'對應物件類別：', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment', @level2type = N'COLUMN', @level2name = N'BelongToType';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'標題', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment', @level2type = N'COLUMN', @level2name = N'Subject';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'內容', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment', @level2type = N'COLUMN', @level2name = N'Content';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'各種Comment自定義用

Logistics Comment : Print Out', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment', @level2type = N'COLUMN', @level2name = N'Remark';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'使用者UID', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment', @level2type = N'COLUMN', @level2name = N'UserUID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'使用者所屬組織UID', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment', @level2type = N'COLUMN', @level2name = N'GroupUID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'0 : 未分類註釋
1 : 訂單註釋
2 : 採購單註釋', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment', @level2type = N'COLUMN', @level2name = N'Type';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'資料狀態：
刪除 = 0,
正常 = 1 (Default),
未審核 = 2,
停用 = 3', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment', @level2type = N'COLUMN', @level2name = N'Status';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment', @level2type = N'COLUMN', @level2name = N'CreatedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment', @level2type = N'COLUMN', @level2name = N'CreatedOn';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment', @level2type = N'COLUMN', @level2name = N'ModifiedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Comment', @level2type = N'COLUMN', @level2name = N'ModifiedOn';

