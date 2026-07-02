CREATE TABLE [dbo].[WMS_HomeAddressRelation] (
    [UID]             UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_HomeAddressRelation_UID] DEFAULT (newid()) NOT NULL,
    [ItemCategoryUID] UNIQUEIDENTIFIER NULL,
    [ItemUID]         UNIQUEIDENTIFIER NULL,
    [SlotUID]         UNIQUEIDENTIFIER NULL,
    [Type]            INT              NULL,
    [OutboundType]    INT              NULL,
    [Sequence]        INT              NULL,
    [Status]          INT              NULL,
    [Description]     NVARCHAR (1000)  NULL,
    [CreatedBy]       VARCHAR (50)     NULL,
    [CreatedOn]       DATETIME         NULL,
    [ModifiedBy]      VARCHAR (50)     NULL,
    [ModifiedOn]      DATETIME         NULL,
    CONSTRAINT [PK_WMS_HomeAddressRelation] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_HomeAddressRelation_Common]
    ON [dbo].[WMS_HomeAddressRelation]([ItemUID] ASC)
    INCLUDE([UID], [ItemCategoryUID], [SlotUID], [Type], [Sequence], [Description], [Status]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);

