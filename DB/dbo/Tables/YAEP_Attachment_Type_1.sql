CREATE TABLE [dbo].[YAEP_Attachment_Type] (
    [UID]                  UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Attachment_Type_UID] DEFAULT (newid()) NOT NULL,
    [BelongToType]         INT              NOT NULL,
    [ID]                   VARCHAR (50)     NOT NULL,
    [Name]                 NVARCHAR (200)   NOT NULL,
    [Description]          NVARCHAR (300)   NULL,
    [Status]               INT              CONSTRAINT [DF_YAEP_Attachment_Type_Status] DEFAULT ((1)) NULL,
    [IsExpireNotification] BIT              NULL,
    [NotifyBeforeDays]     INT              NULL,
    [CreatedBy]            NVARCHAR (50)    NULL,
    [CreatedOn]            DATETIME         CONSTRAINT [DF_YAEP_Attachment_Type_CreatedOn] DEFAULT (getdate()) NULL,
    [ModifiedBy]           NVARCHAR (50)    NULL,
    [ModifiedOn]           DATETIME         CONSTRAINT [DF_YAEP_Attachment_Type_ModifiedOn] DEFAULT (getdate()) NULL,
    CONSTRAINT [PK_YAEP_Attachment_Type] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

