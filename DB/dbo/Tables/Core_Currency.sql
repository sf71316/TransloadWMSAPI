CREATE TABLE [dbo].[Core_Currency] (
    [UID]         UNIQUEIDENTIFIER NOT NULL,
    [ID]          VARCHAR (50)     NOT NULL,
    [Name]        NVARCHAR (100)   NULL,
    [Description] NVARCHAR (200)   NULL,
    [Status]      INT              NULL,
    [CreatedBy]   NVARCHAR (50)    NULL,
    [CreatedOn]   DATETIME         NULL,
    [ModifiedBy]  NVARCHAR (50)    NULL,
    [ModifiedOn]  DATETIME         NULL
);

