CREATE TABLE [dbo].[WMS_TIcket_Relation] (
    [UID]        UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_TIcket_Relation_UID] DEFAULT (newid()) NOT NULL,
    [ParentUID]  UNIQUEIDENTIFIER NOT NULL,
    [TicketUID]  UNIQUEIDENTIFIER NOT NULL,
    [Status]     INT              NOT NULL,
    [CreatedBy]  VARCHAR (50)     NULL,
    [CreatedOn]  DATETIME         CONSTRAINT [DF_WMS_TIcket_Relation_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy] VARCHAR (50)     NULL,
    [ModifiedOn] DATETIME         CONSTRAINT [DF_WMS_TIcket_Relation_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_TIcket_Relation] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

