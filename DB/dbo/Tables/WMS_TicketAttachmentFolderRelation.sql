CREATE TABLE [dbo].[WMS_TicketAttachmentFolderRelation] (
    [UID]                 UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_TicketAttachmentFolderRelation_UID] DEFAULT (newid()) NOT NULL,
    [BelongToUID]         UNIQUEIDENTIFIER NOT NULL,
    [BelongToType]        INT              NOT NULL,
    [AttachmentFolderUID] UNIQUEIDENTIFIER NOT NULL,
    [Status]              BIT              NOT NULL,
    [CreatedBy]           VARCHAR (50)     NULL,
    [CreatedOn]           DATETIME         CONSTRAINT [DF_WMS_TicketAttachmentFolderRelation_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]          VARCHAR (50)     NULL,
    [ModifiedOn]          DATETIME         CONSTRAINT [DF_WMS_TicketAttachmentFolderRelation_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_TicketAttachmentFolderRelation] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

