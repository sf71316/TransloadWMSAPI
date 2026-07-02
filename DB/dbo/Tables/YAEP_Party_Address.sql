CREATE TABLE [dbo].[YAEP_Party_Address] (
    [UID]         UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Party_Address_UID] DEFAULT (newid()) NOT NULL,
    [PartyUID]    UNIQUEIDENTIFIER NOT NULL,
    [ID]          VARCHAR (50)     NULL,
    [Name]        VARCHAR (100)    NULL,
    [Description] NVARCHAR (200)   NULL,
    [Type]        INT              NULL,
    [Status]      INT              CONSTRAINT [DF_YAEP_Party_Address_Status] DEFAULT ((1)) NOT NULL,
    [Country]     VARCHAR (10)     NOT NULL,
    [State]       VARCHAR (10)     NOT NULL,
    [City]        VARCHAR (30)     NOT NULL,
    [Zip]         VARCHAR (30)     NOT NULL,
    [Address1]    NVARCHAR (100)   NOT NULL,
    [Address2]    NVARCHAR (100)   NULL,
    [Address3]    NVARCHAR (100)   NULL,
    [Email]       NVARCHAR (100)   NULL,
    [PhoneHome]   VARCHAR (50)     NULL,
    [PhoneCell]   VARCHAR (50)     NULL,
    [PhoneOffice] VARCHAR (50)     NULL,
    [FaxHome]     VARCHAR (50)     NULL,
    [FaxOffice]   VARCHAR (50)     NULL,
    [IsDefault]   BIT              NULL,
    [CreatedBy]   NVARCHAR (50)    NULL,
    [CreatedOn]   DATETIME         CONSTRAINT [DF_YAEP_Party_Address_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]  NVARCHAR (50)    NULL,
    [ModifiedOn]  DATETIME         CONSTRAINT [DF_YAEP_Party_Address_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_Party_Address] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_YAEP_Party_Address_YAEP_Party] FOREIGN KEY ([PartyUID]) REFERENCES [dbo].[YAEP_Party] ([UID]) ON DELETE CASCADE NOT FOR REPLICATION
);


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Party_Address', @level2type = N'COLUMN', @level2name = N'CreatedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Party_Address', @level2type = N'COLUMN', @level2name = N'CreatedOn';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Party_Address', @level2type = N'COLUMN', @level2name = N'ModifiedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_Party_Address', @level2type = N'COLUMN', @level2name = N'ModifiedOn';

