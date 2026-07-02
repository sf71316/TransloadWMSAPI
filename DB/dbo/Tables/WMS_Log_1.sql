CREATE TABLE [dbo].[WMS_Log] (
    [UID]                 UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Log_UID] DEFAULT (newid()) NOT NULL,
    [CreatedOn]           DATETIME         CONSTRAINT [DF_YAEP_Log_CreatedOn] DEFAULT (getutcdate()) NOT NULL,
    [Level]               NVARCHAR (50)    NOT NULL,
    [Content]             NVARCHAR (3000)  NOT NULL,
    [ExceptionMessage]    NVARCHAR (300)   NULL,
    [ExceptionStackTrace] NVARCHAR (MAX)   NULL,
    [MachineName]         NVARCHAR (50)    NULL,
    [Source]              NVARCHAR (300)   NULL,
    [ThreadId]            INT              NULL,
    [Type]                NVARCHAR (50)    NULL,
    [Logger]              NVARCHAR (100)   NULL,
    [IP]                  VARCHAR (15)     NULL,
    [Application]         NVARCHAR (100)   NULL,
    [SubApplication]      NVARCHAR (100)   NULL,
    [Alias]               NVARCHAR (100)   NULL,
    [BelongToType]        INT              NULL,
    [BelongToUID]         VARCHAR (36)     NULL,
    [BelongToRemark]      NVARCHAR (100)   NULL,
    [ObjectBefore]        NVARCHAR (MAX)   NULL,
    [ObjectAfter]         NVARCHAR (MAX)   NULL,
    CONSTRAINT [PK_YAEP_Log] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

