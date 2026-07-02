CREATE TABLE [dbo].[YAEP_Item_Category] (
    [UID]         UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Item_Category_UID] DEFAULT (newid()) NOT NULL,
    [GroupUID]    UNIQUEIDENTIFIER NOT NULL,
    [ID]          NVARCHAR (100)   NOT NULL,
    [Name]        NVARCHAR (100)   NOT NULL,
    [Status]      INT              CONSTRAINT [DF_YAEP_Item_Category_Status] DEFAULT ((1)) NOT NULL,
    [Type]        INT              CONSTRAINT [DF_YAEP_Item_Category_Type] DEFAULT ((0)) NOT NULL,
    [Description] NVARCHAR (300)   NULL,
    [CreatedBy]   VARCHAR (50)     NULL,
    [CreatedOn]   DATETIME         CONSTRAINT [DF_YAEP_Item_Category_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]  VARCHAR (50)     NULL,
    [ModifiedOn]  DATETIME         CONSTRAINT [DF_YAEP_Item_Category_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_Item_Category] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

