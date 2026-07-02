CREATE TABLE [dbo].[YAEP_City] (
    [UID]         UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_City_UID] DEFAULT (newid()) NOT NULL,
    [ID]          VARCHAR (50)     NOT NULL,
    [Country]     VARCHAR (10)     NOT NULL,
    [State]       VARCHAR (10)     NOT NULL,
    [Name]        NVARCHAR (50)    NOT NULL,
    [Description] NVARCHAR (200)   NULL,
    [Latitude]    VARCHAR (20)     NULL,
    [Longtitude]  VARCHAR (20)     NULL,
    [Sort]        INT              CONSTRAINT [DF_YAEP_City_Sort] DEFAULT ((0)) NULL,
    [Status]      INT              CONSTRAINT [DF_YAEP_City_Status_1] DEFAULT ((1)) NULL,
    [CreatedBy]   NVARCHAR (50)    NULL,
    [CreatedOn]   DATETIME         CONSTRAINT [DF_YAEP_City_CreatedOn_1] DEFAULT (getdate()) NULL,
    [ModifiedBy]  NVARCHAR (50)    NULL,
    [ModifiedOn]  DATETIME         CONSTRAINT [DF_YAEP_City_ModifiedOn_1] DEFAULT (getdate()) NULL,
    CONSTRAINT [PK_YAEP_City] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_YAEP_City_YAEP_Country] FOREIGN KEY ([Country]) REFERENCES [dbo].[YAEP_Country] ([ID]) NOT FOR REPLICATION,
    CONSTRAINT [FK_YAEP_City_YAEP_State] FOREIGN KEY ([State]) REFERENCES [dbo].[YAEP_State] ([ID]) NOT FOR REPLICATION
);


GO
ALTER TABLE [dbo].[YAEP_City] NOCHECK CONSTRAINT [FK_YAEP_City_YAEP_Country];


GO
ALTER TABLE [dbo].[YAEP_City] NOCHECK CONSTRAINT [FK_YAEP_City_YAEP_State];


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'城市', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_City';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'識別編號', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_City', @level2type = N'COLUMN', @level2name = N'UID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'識別碼', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_City', @level2type = N'COLUMN', @level2name = N'ID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'城市名稱', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_City', @level2type = N'COLUMN', @level2name = N'Name';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'描述', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_City', @level2type = N'COLUMN', @level2name = N'Description';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'資料狀態：
刪除 = 0,
正常 = 1 (Default),
未審核 = 2,
停用 = 3', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_City', @level2type = N'COLUMN', @level2name = N'Status';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_City', @level2type = N'COLUMN', @level2name = N'CreatedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_City', @level2type = N'COLUMN', @level2name = N'CreatedOn';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_City', @level2type = N'COLUMN', @level2name = N'ModifiedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_City', @level2type = N'COLUMN', @level2name = N'ModifiedOn';

