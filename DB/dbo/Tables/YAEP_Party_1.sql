CREATE TABLE [dbo].[YAEP_Party] (
    [UID]            UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Party_UID] DEFAULT (newid()) NOT NULL,
    [GroupUID]       UNIQUEIDENTIFIER NOT NULL,
    [ID]             NVARCHAR (50)    NOT NULL,
    [Name]           NVARCHAR (100)   NOT NULL,
    [Status]         INT              CONSTRAINT [DF_YAEP_Party_Status] DEFAULT ((1)) NOT NULL,
    [Description]    NVARCHAR (200)   NULL,
    [Country]        NVARCHAR (20)    NULL,
    [State]          NVARCHAR (20)    NULL,
    [City]           NVARCHAR (50)    NULL,
    [Zip]            NVARCHAR (20)    NULL,
    [Address]        NVARCHAR (200)   NULL,
    [Phone]          VARCHAR (30)     NULL,
    [PhoneExtension] VARCHAR (10)     NULL,
    [Fax]            VARCHAR (30)     NULL,
    [Email]          VARCHAR (100)    NULL,
    [CreatedBy]      NVARCHAR (50)    NULL,
    [CreatedOn]      DATETIME         CONSTRAINT [DF_YAEP_Party_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]     NVARCHAR (50)    NULL,
    [ModifiedOn]     DATETIME         CONSTRAINT [DF_YAEP_Party_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_Party] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Party', @level2type = N'COLUMN', @level2name = N'CreatedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Party', @level2type = N'COLUMN', @level2name = N'CreatedOn';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Party', @level2type = N'COLUMN', @level2name = N'ModifiedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Party', @level2type = N'COLUMN', @level2name = N'ModifiedOn';

