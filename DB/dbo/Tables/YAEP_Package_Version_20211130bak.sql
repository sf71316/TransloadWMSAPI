CREATE TABLE [dbo].[YAEP_Package_Version_20211130bak] (
    [UID]          UNIQUEIDENTIFIER NOT NULL,
    [ItemUID]      UNIQUEIDENTIFIER NOT NULL,
    [VersionId]    NVARCHAR (100)   NOT NULL,
    [Status]       INT              NOT NULL,
    [SerialNumber] BIGINT           NOT NULL,
    [CreatedBy]    VARCHAR (50)     NULL,
    [CreatedOn]    DATETIME         NULL,
    [ModifiedBy]   VARCHAR (50)     NULL,
    [ModifiedOn]   DATETIME         NULL
);

