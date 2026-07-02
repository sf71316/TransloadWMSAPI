CREATE TABLE [dbo].[YAEP_Party_Type_Relation] (
    [PartyUID]   UNIQUEIDENTIFIER NOT NULL,
    [TypeUID]    UNIQUEIDENTIFIER NOT NULL,
    [Status]     INT              CONSTRAINT [DF_YAEP_Party_Type_Relation_Status] DEFAULT ((1)) NOT NULL,
    [CreatedBy]  NVARCHAR (50)    NULL,
    [CreatedOn]  DATETIME         CONSTRAINT [DF_YAEP_Party_Type_Relation_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy] NVARCHAR (50)    NULL,
    [ModifiedOn] DATETIME         CONSTRAINT [DF_YAEP_Party_Type_Relation_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_Party_Type_Relation] PRIMARY KEY CLUSTERED ([PartyUID] ASC, [TypeUID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_YAEP_Party_Type_Relation_YAEP_Party] FOREIGN KEY ([PartyUID]) REFERENCES [dbo].[YAEP_Party] ([UID]) ON DELETE CASCADE NOT FOR REPLICATION,
    CONSTRAINT [FK_YAEP_Party_Type_Relation_YAEP_Party_Type] FOREIGN KEY ([TypeUID]) REFERENCES [dbo].[YAEP_Party_Type] ([UID]) ON DELETE CASCADE NOT FOR REPLICATION
);


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Party_Type_Relation', @level2type = N'COLUMN', @level2name = N'CreatedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Party_Type_Relation', @level2type = N'COLUMN', @level2name = N'CreatedOn';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Party_Type_Relation', @level2type = N'COLUMN', @level2name = N'ModifiedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Party_Type_Relation', @level2type = N'COLUMN', @level2name = N'ModifiedOn';

