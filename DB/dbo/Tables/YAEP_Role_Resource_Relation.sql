CREATE TABLE [dbo].[YAEP_Role_Resource_Relation] (
    [RoleUID]     UNIQUEIDENTIFIER NOT NULL,
    [ResourceUID] UNIQUEIDENTIFIER NOT NULL,
    [Permission]  INT              NOT NULL,
    CONSTRAINT [PK_YAEP_Role_Resource_Relation] PRIMARY KEY CLUSTERED ([RoleUID] ASC, [ResourceUID] ASC) WITH (FILLFACTOR = 80)
);

