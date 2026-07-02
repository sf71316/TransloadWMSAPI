CREATE TABLE [dbo].[YAEP_Resource_Path] (
    [Ancestor]   UNIQUEIDENTIFIER NOT NULL,
    [Descendant] UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT [PK_YAEP_Resource_Path] PRIMARY KEY CLUSTERED ([Ancestor] ASC, [Descendant] ASC) WITH (FILLFACTOR = 80)
);

