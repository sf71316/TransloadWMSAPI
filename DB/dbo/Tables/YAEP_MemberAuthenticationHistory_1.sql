CREATE TABLE [dbo].[YAEP_MemberAuthenticationHistory] (
    [UID]             UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_MemberAuthenticationHistory_UID] DEFAULT (newsequentialid()) NOT NULL,
    [BelongTo]        UNIQUEIDENTIFIER NOT NULL,
    [Account]         VARCHAR (50)     NOT NULL,
    [Type]            INT              CONSTRAINT [DF_YAEP_MemberAuthenticationHistory_Type] DEFAULT ((1)) NOT NULL,
    [Identification]  VARCHAR (100)    NULL,
    [ClientIP]        VARCHAR (20)     NULL,
    [MemberName]      VARCHAR (100)    NULL,
    [Path]            VARCHAR (100)    NULL,
    [ApplicationName] VARCHAR (50)     NULL,
    [DeviceMode]      INT              CONSTRAINT [DF_YAEP_MemberAuthenticationHistory_DeviceMode] DEFAULT ((1)) NULL,
    [Remark]          VARCHAR (300)    NULL,
    [CreatedOn]       DATETIME         CONSTRAINT [DF_YAEP_MemberAuthenticationHistory_CreatedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_YAEP_MemberAuthenticationHistory] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'Login History Type
0 : Unknow
100 : Login
200 : Logout
300 : Timeout
400 : Kickout
500 : Conflict', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_MemberAuthenticationHistory', @level2type = N'COLUMN', @level2name = N'Type';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'應用程式名稱', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_MemberAuthenticationHistory', @level2type = N'COLUMN', @level2name = N'ApplicationName';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'DeviceType
0 : Unknow
100 : Web
200 : Web Service
300 : Windows Application
400 : Windows Service
500 : Device App', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_MemberAuthenticationHistory', @level2type = N'COLUMN', @level2name = N'DeviceMode';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'備註', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_MemberAuthenticationHistory', @level2type = N'COLUMN', @level2name = N'Remark';

