CREATE TABLE [dbo].[YAEP_Comment_Centralized_Observers] (
    [UID]         UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Comment_Centralized_Observers_UID] DEFAULT (newid()) NOT NULL,
    [CommentUID]  UNIQUEIDENTIFIER NOT NULL,
    [ReferTo]     NVARCHAR (100)   NOT NULL,
    [Status]      INT              CONSTRAINT [DF_YAEP_Comment_Centralized_Observers_Status] DEFAULT ((1)) NOT NULL,
    [Description] NVARCHAR (200)   NULL,
    [ID]          NVARCHAR (50)    NULL,
    [Type]        INT              NULL,
    [CreatedBy]   NVARCHAR (50)    NULL,
    [CreatedOn]   DATETIME         CONSTRAINT [DF_YAEP_Comment_Centralized_Observers_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]  NVARCHAR (50)    NULL,
    [ModifiedOn]  DATETIME         CONSTRAINT [DF_YAEP_Comment_Centralized_Observers_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_Comment_Centralized_Observers] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_YAEP_Comment_Centralized_Observers_YAEP_Comment_Centralized] FOREIGN KEY ([CommentUID]) REFERENCES [dbo].[YAEP_Comment_Centralized] ([UID]) ON DELETE CASCADE NOT FOR REPLICATION
);

