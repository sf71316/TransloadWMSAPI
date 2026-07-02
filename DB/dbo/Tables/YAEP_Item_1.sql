CREATE TABLE [dbo].[YAEP_Item] (
    [UID]         UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Item_UID] DEFAULT (newid()) NOT NULL,
    [GroupUID]    UNIQUEIDENTIFIER NOT NULL,
    [ID]          NVARCHAR (100)   NOT NULL,
    [Name]        NVARCHAR (100)   NOT NULL,
    [Status]      INT              CONSTRAINT [DF_YAEP_Item_Status] DEFAULT ((1)) NOT NULL,
    [Type]        INT              CONSTRAINT [DF_YAEP_Item_Type] DEFAULT ((0)) NOT NULL,
    [Description] NVARCHAR (300)   NULL,
    [CreatedBy]   NVARCHAR (50)    NULL,
    [CreatedOn]   DATETIME         CONSTRAINT [DF_YAEP_Item_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]  NVARCHAR (50)    NULL,
    [ModifiedOn]  DATETIME         CONSTRAINT [DF_YAEP_Item_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_Item] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_YAEP_Item_Common]
    ON [dbo].[YAEP_Item]([UID] ASC)
    INCLUDE([Type], [Description], [GroupUID], [ID], [Name], [Status], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_YAEP_Item_ID]
    ON [dbo].[YAEP_Item]([ID] ASC, [Status] ASC)
    INCLUDE([UID]) WITH (FILLFACTOR = 80);


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Item', @level2type = N'COLUMN', @level2name = N'CreatedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Item', @level2type = N'COLUMN', @level2name = N'CreatedOn';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Item', @level2type = N'COLUMN', @level2name = N'ModifiedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Item', @level2type = N'COLUMN', @level2name = N'ModifiedOn';

