CREATE TABLE [dbo].[WMS_Label] (
    [UID]          UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Label_UID] DEFAULT (newid()) NOT NULL,
    [ID]           NVARCHAR (100)   NULL,
    [Name]         NVARCHAR (100)   NULL,
    [Type]         INT              NULL,
    [BelongToType] INT              NULL,
    [BelongToUID]  UNIQUEIDENTIFIER NOT NULL,
    [FileUID]      UNIQUEIDENTIFIER NOT NULL,
    [Content]      VARCHAR (50)     NULL,
    [Status]       INT              NOT NULL,
    [Description]  NVARCHAR (1000)  NULL,
    [CreatedBy]    VARCHAR (50)     NULL,
    [CreatedOn]    DATETIME         CONSTRAINT [DF_WMS_Label_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]   VARCHAR (50)     NULL,
    [ModifiedOn]   DATETIME         CONSTRAINT [DF_WMS_Label_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_Label] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_Label_Generic]
    ON [dbo].[WMS_Label]([BelongToUID] ASC)
    INCLUDE([Content], [UID], [Status]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);

