CREATE TABLE [dbo].[WMS_Sequence] (
    [UID]           UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Sequence_UID] DEFAULT (newid()) NOT NULL,
    [BelongToUID]   VARCHAR (100)    NOT NULL,
    [BelongToTag]   VARCHAR (100)    NOT NULL,
    [SequenceValue] INT              NOT NULL,
    [CreatedBy]     VARCHAR (50)     NULL,
    [CreatedOn]     DATETIME         CONSTRAINT [DF_WMS_Sequence_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]    VARCHAR (50)     NULL,
    [ModifiedOn]    DATETIME         CONSTRAINT [DF_WMS_Sequence_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_Sequence] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
ALTER TABLE [dbo].[WMS_Sequence] SET (LOCK_ESCALATION = DISABLE);


GO
CREATE UNIQUE NONCLUSTERED INDEX [IX_WMS_Sequence]
    ON [dbo].[WMS_Sequence]([BelongToUID] ASC, [BelongToTag] ASC)
    INCLUDE([SequenceValue]) WITH (FILLFACTOR = 80);

