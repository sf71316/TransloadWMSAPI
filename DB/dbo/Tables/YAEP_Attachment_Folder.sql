CREATE TABLE [dbo].[YAEP_Attachment_Folder] (
    [UID]          UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Attachment_Category_UID] DEFAULT (newid()) NOT NULL,
    [ParentUID]    UNIQUEIDENTIFIER NULL,
    [BelongToUID]  UNIQUEIDENTIFIER NULL,
    [BelongToType] INT              CONSTRAINT [DF_YAEP_Attachment_Category_Belong_To_Type] DEFAULT ((0)) NOT NULL,
    [Name]         NVARCHAR (200)   NULL,
    [Description]  NVARCHAR (300)   NULL,
    [Status]       INT              CONSTRAINT [DF_YAEP_AttachmentCategory_Status] DEFAULT ((1)) NULL,
    [CreatedBy]    NVARCHAR (50)    NULL,
    [CreatedOn]    DATETIME         CONSTRAINT [DF_YAEP_AttachmentCategory_CreatedOn] DEFAULT (getdate()) NULL,
    [ModifiedBy]   NVARCHAR (50)    NULL,
    [ModifiedOn]   DATETIME         CONSTRAINT [DF_YAEP_AttachmentCategory_ModifiedOn] DEFAULT (getdate()) NULL,
    CONSTRAINT [PK_YAEP_AttachmentCategory] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_YAEP_Attachment_Folder_YAEP_Attachment_Folder] FOREIGN KEY ([ParentUID]) REFERENCES [dbo].[YAEP_Attachment_Folder] ([UID]) NOT FOR REPLICATION
);


GO
ALTER TABLE [dbo].[YAEP_Attachment_Folder] NOCHECK CONSTRAINT [FK_YAEP_Attachment_Folder_YAEP_Attachment_Folder];

