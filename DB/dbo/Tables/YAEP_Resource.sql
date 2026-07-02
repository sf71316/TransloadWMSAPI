CREATE TABLE [dbo].[YAEP_Resource] (
    [UID]         UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Resource_UID] DEFAULT (newid()) NOT NULL,
    [ParentUID]   UNIQUEIDENTIFIER NOT NULL,
    [ID]          VARCHAR (50)     NULL,
    [Name]        NVARCHAR (100)   NOT NULL,
    [Description] NVARCHAR (200)   NULL,
    [Type]        INT              CONSTRAINT [DF_YAEP_Resource_Type] DEFAULT ((0)) NULL,
    [Status]      INT              CONSTRAINT [DF_ResourceEntity_Status] DEFAULT ((1)) NULL,
    [Sort]        INT              CONSTRAINT [DF_YAEP_Resource_Sort] DEFAULT ((0)) NULL,
    [CreatedBy]   NVARCHAR (50)    NULL,
    [CreatedOn]   DATETIME         CONSTRAINT [DF_YAEP_Resource_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]  NVARCHAR (50)    NULL,
    [ModifiedOn]  DATETIME         CONSTRAINT [DF_YAEP_Resource_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_Resource] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_YAEP_Resource_Self] FOREIGN KEY ([ParentUID]) REFERENCES [dbo].[YAEP_Resource] ([UID]) NOT FOR REPLICATION
);


GO
ALTER TABLE [dbo].[YAEP_Resource] NOCHECK CONSTRAINT [FK_YAEP_Resource_Self];


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'資源', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Resource';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'識別碼', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Resource', @level2type = N'COLUMN', @level2name = N'UID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'父項編號', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Resource', @level2type = N'COLUMN', @level2name = N'ParentUID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Resource', @level2type = N'COLUMN', @level2name = N'ID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'名稱', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Resource', @level2type = N'COLUMN', @level2name = N'Name';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'描述', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Resource', @level2type = N'COLUMN', @level2name = N'Description';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Resource', @level2type = N'COLUMN', @level2name = N'Type';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'資料狀態：
刪除 = 0,
啟用 = 1 (Default)', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Resource', @level2type = N'COLUMN', @level2name = N'Status';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Resource', @level2type = N'COLUMN', @level2name = N'CreatedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Resource', @level2type = N'COLUMN', @level2name = N'CreatedOn';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Resource', @level2type = N'COLUMN', @level2name = N'ModifiedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Resource', @level2type = N'COLUMN', @level2name = N'ModifiedOn';

