CREATE TABLE [dbo].[YAEP_Resource_SiteMap] (
    [ResourceUID]  UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Resource_SiteMap_ResourceUID] DEFAULT (newid()) NOT NULL,
    [ResourceName] NVARCHAR (100)   NOT NULL,
    [Icon]         VARCHAR (50)     NULL,
    [Path]         NVARCHAR (200)   NULL,
    [Remark]       VARCHAR (50)     NULL,
    [LocaleId]     VARCHAR (50)     NULL,
    [IsDisplay]    BIT              CONSTRAINT [DF_YAEP_Resource_SiteMap_IsDisplay] DEFAULT ((1)) NOT NULL,
    CONSTRAINT [PK_YAEP_Resource_SiteMap] PRIMARY KEY CLUSTERED ([ResourceUID] ASC) WITH (FILLFACTOR = 80)
);

