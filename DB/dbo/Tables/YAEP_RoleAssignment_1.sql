CREATE TABLE [dbo].[YAEP_RoleAssignment] (
    [RoleUID]     UNIQUEIDENTIFIER NOT NULL,
    [RelationUID] UNIQUEIDENTIFIER NOT NULL,
    [Type]        INT              NOT NULL,
    [CreatedBy]   NVARCHAR (50)    NULL,
    [CreatedOn]   DATETIME         CONSTRAINT [DF_YAEP_RoleAssignment_CreatedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_RoleAssignment] PRIMARY KEY CLUSTERED ([RoleUID] ASC, [RelationUID] ASC) WITH (FILLFACTOR = 80)
);


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'角色類型：
Role = 0
Group = 100,
User = 200 ', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_RoleAssignment', @level2type = N'COLUMN', @level2name = N'Type';

