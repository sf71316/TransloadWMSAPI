CREATE TABLE [dbo].[Core_Zip] (
    [UID]         UNIQUEIDENTIFIER NOT NULL,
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
    [ModifiedOn]  DATETIME         NULL
);

