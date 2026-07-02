CREATE TABLE [dbo].[YAEP_Group] (
    [UID]            UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Group_UID] DEFAULT (newid()) NOT NULL,
    [ID]             NVARCHAR (50)    NOT NULL,
    [ParentUID]      UNIQUEIDENTIFIER NULL,
    [Name]           NVARCHAR (50)    NOT NULL,
    [Description]    NVARCHAR (200)   NULL,
    [Abbrev]         NVARCHAR (50)    NULL,
    [Type]           INT              CONSTRAINT [DF_YAEP_Group_Type] DEFAULT ((0)) NOT NULL,
    [Status]         INT              CONSTRAINT [DF_GroupEntity_Status] DEFAULT ((1)) NOT NULL,
    [Sort]           INT              CONSTRAINT [DF_YAEP_Group_Sort] DEFAULT ((0)) NULL,
    [CreatedBy]      NVARCHAR (50)    NULL,
    [CreatedOn]      DATETIME         CONSTRAINT [DF_YAEP_Group_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]     NVARCHAR (50)    NULL,
    [ModifiedOn]     DATETIME         CONSTRAINT [DF_YAEP_Group_ModifiedOn] DEFAULT (getutcdate()) NULL,
    [DefaultRoleUID] UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT [PK_YAEP_Group] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_YAEP_Group_YAEP_Group] FOREIGN KEY ([ParentUID]) REFERENCES [dbo].[YAEP_Group] ([UID]) NOT FOR REPLICATION
);


GO
ALTER TABLE [dbo].[YAEP_Group] NOCHECK CONSTRAINT [FK_YAEP_Group_YAEP_Group];


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'群組', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Group';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'識別碼', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Group', @level2type = N'COLUMN', @level2name = N'UID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'編號', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Group', @level2type = N'COLUMN', @level2name = N'ID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'父項編號', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Group', @level2type = N'COLUMN', @level2name = N'ParentUID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'名稱', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Group', @level2type = N'COLUMN', @level2name = N'Name';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'描述', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Group', @level2type = N'COLUMN', @level2name = N'Description';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'簡稱', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Group', @level2type = N'COLUMN', @level2name = N'Abbrev';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Group', @level2type = N'COLUMN', @level2name = N'Type';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'資料狀態：
刪除 = 0,
正常 = 1 (Default),
未審核 = 2,
停用 = 3', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Group', @level2type = N'COLUMN', @level2name = N'Status';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Group', @level2type = N'COLUMN', @level2name = N'CreatedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Group', @level2type = N'COLUMN', @level2name = N'CreatedOn';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Group', @level2type = N'COLUMN', @level2name = N'ModifiedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Group', @level2type = N'COLUMN', @level2name = N'ModifiedOn';

