CREATE TABLE [dbo].[WMS_Space_Relation] (
    [UID]           UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Space_Relation_UID] DEFAULT (newid()) NOT NULL,
    [SpaceUID]      UNIQUEIDENTIFIER NOT NULL,
    [SpaceType]     INT              NOT NULL,
    [NeightberType] INT              NOT NULL,
    [NeighberUID]   UNIQUEIDENTIFIER NOT NULL,
    [Status]        BIT              NOT NULL,
    [CreatedBy]     VARCHAR (50)     NULL,
    [CreatedOn]     DATETIME         CONSTRAINT [DF_WMS_Space_Relation_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]    VARCHAR (50)     NULL,
    [ModifiedOn]    DATETIME         CONSTRAINT [DF_WMS_Space_Relation_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_Space_Relation] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

