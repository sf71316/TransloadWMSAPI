CREATE TABLE [dbo].[YAEP_Attachment] (
    [UID]           UNIQUEIDENTIFIER NOT NULL,
    [FileUID]       UNIQUEIDENTIFIER NOT NULL,
    [FolderUID]     UNIQUEIDENTIFIER NOT NULL,
    [BelongToUID]   UNIQUEIDENTIFIER NOT NULL,
    [BelongToType]  INT              NOT NULL,
    [FileName]      NVARCHAR (300)   NOT NULL,
    [FileExtension] VARCHAR (50)     NOT NULL,
    [ContentType]   VARCHAR (100)    NOT NULL,
    [Description]   NVARCHAR (300)   NULL,
    [Status]        INT              CONSTRAINT [DF_YAEP_Attachment_Status] DEFAULT ((1)) NULL,
    [Thumb]         VARCHAR (100)    NULL,
    [TypeUID]       UNIQUEIDENTIFIER NULL,
    [EffectiveDate] DATETIME         NULL,
    [ExpiryDate]    DATETIME         NULL,
    [ReferToUID]    UNIQUEIDENTIFIER NULL,
    [Remark]        NVARCHAR (200)   NULL,
    [IsDefault]     BIT              NULL,
    [CreatedBy]     NVARCHAR (50)    NULL,
    [CreatedOn]     DATETIME         CONSTRAINT [DF_YAEP_Attachment_CreatedOn] DEFAULT (getdate()) NULL,
    [ModifiedBy]    NVARCHAR (50)    NULL,
    [ModifiedOn]    DATETIME         CONSTRAINT [DF_YAEP_Attachment_ModifiedOn] DEFAULT (getdate()) NULL,
    CONSTRAINT [PK_YAEP_Attachment] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_YAEP_Attachment_YAEP_Attachment_Folder] FOREIGN KEY ([FolderUID]) REFERENCES [dbo].[YAEP_Attachment_Folder] ([UID]) NOT FOR REPLICATION,
    CONSTRAINT [FK_YAEP_Attachment_YAEP_Files] FOREIGN KEY ([FileUID]) REFERENCES [dbo].[YAEP_Files] ([UID]) ON DELETE CASCADE NOT FOR REPLICATION
);


GO
ALTER TABLE [dbo].[YAEP_Attachment] NOCHECK CONSTRAINT [FK_YAEP_Attachment_YAEP_Attachment_Folder];

