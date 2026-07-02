CREATE TABLE [dbo].[YAEP_Zip] (
    [UID]         UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Zip_UID] DEFAULT (newid()) ROWGUIDCOL NOT NULL,
    [ID]          VARCHAR (20)     NOT NULL,
    [Description] NVARCHAR (200)   NULL,
    [City]        VARCHAR (60)     NOT NULL,
    [State]       VARCHAR (10)     NOT NULL,
    [Country]     VARCHAR (10)     NOT NULL,
    [Latitude]    VARCHAR (20)     NULL,
    [Longtitude]  VARCHAR (20)     NULL,
    [Region]      VARCHAR (20)     NULL,
    [Division]    NVARCHAR (50)    NULL,
    [Status]      INT              NOT NULL,
    [CreatedBy]   NVARCHAR (50)    NULL,
    [CreatedOn]   DATETIME         NULL,
    [ModifiedBy]  NVARCHAR (50)    NULL,
    [ModifiedOn]  DATETIME         NULL,
    CONSTRAINT [PK_YAEP_Zip] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_YAEP_Zip_Common]
    ON [dbo].[YAEP_Zip]([ID] ASC, [Status] ASC)
    INCLUDE([Description], [City], [State], [Country], [Latitude], [Longtitude], [Region], [Division]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);

