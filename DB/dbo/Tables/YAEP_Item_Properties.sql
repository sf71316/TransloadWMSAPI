CREATE TABLE [dbo].[YAEP_Item_Properties] (
    [UID]      UNIQUEIDENTIFIER NOT NULL,
    [ItemUID]  UNIQUEIDENTIFIER NOT NULL,
    [Name]     NVARCHAR (50)    NOT NULL,
    [Value]    NVARCHAR (300)   CONSTRAINT [DF_YAEP_Item_Properties_Value] DEFAULT ('') NULL,
    [DataType] INT              NOT NULL,
    CONSTRAINT [PK_Item_Properties] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_YAEP_Item_Properties_YAEP_Item] FOREIGN KEY ([ItemUID]) REFERENCES [dbo].[YAEP_Item] ([UID]) ON DELETE CASCADE NOT FOR REPLICATION
);


GO
CREATE NONCLUSTERED INDEX [IX_YAEP_Item_Properties_Query]
    ON [dbo].[YAEP_Item_Properties]([Name] ASC, [Value] ASC) WITH (FILLFACTOR = 80);

