CREATE TABLE [dbo].[YAEP_Files] (
    [UID]        UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Files_UID] DEFAULT (newid()) NOT NULL,
    [Name]       VARCHAR (100)    NULL,
    [Path]       VARCHAR (100)    NULL,
    [Remark]     VARCHAR (100)    NULL,
    [Status]     INT              NOT NULL,
    [CreatedBy]  VARCHAR (50)     NULL,
    [CreatedOn]  DATETIME         CONSTRAINT [DF_YAEP_Files_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy] VARCHAR (50)     NULL,
    [ModifiedOn] DATETIME         CONSTRAINT [DF_YAEP_Files_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_Files] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

