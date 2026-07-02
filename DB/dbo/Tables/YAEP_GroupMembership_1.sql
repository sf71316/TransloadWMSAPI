CREATE TABLE [dbo].[YAEP_GroupMembership] (
    [GroupUID]  UNIQUEIDENTIFIER NOT NULL,
    [UserUID]   UNIQUEIDENTIFIER NOT NULL,
    [CreatedBy] NVARCHAR (50)    NULL,
    [CreatedOn] DATETIME         CONSTRAINT [DF_YAEP_GroupMembership_CreatedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_GroupMembership] PRIMARY KEY CLUSTERED ([GroupUID] ASC, [UserUID] ASC) WITH (FILLFACTOR = 80)
);

