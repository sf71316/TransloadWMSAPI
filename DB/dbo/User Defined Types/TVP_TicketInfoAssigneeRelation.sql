CREATE TYPE [dbo].[TVP_TicketInfoAssigneeRelation] AS TABLE (
    [UID]           UNIQUEIDENTIFIER NOT NULL,
    [GroupUID]      UNIQUEIDENTIFIER NULL,
    [TicketInfoUID] UNIQUEIDENTIFIER NULL,
    [Status]        INT              NULL,
    [Description]   NVARCHAR (1000)  NULL,
    [CreatedBy]     VARCHAR (50)     NULL,
    [CreatedOn]     DATETIME         NULL,
    [ModifiedBy]    VARCHAR (50)     NULL,
    [ModifiedOn]    DATETIME         NULL,
    PRIMARY KEY NONCLUSTERED ([UID] ASC));

