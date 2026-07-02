CREATE TABLE [dbo].[YAEP_MemberOnline] (
    [Account]         VARCHAR (50)     NOT NULL,
    [BelongTo]        UNIQUEIDENTIFIER NOT NULL,
    [Identification]  VARCHAR (100)    NOT NULL,
    [IdleInterval]    INT              CONSTRAINT [DF_YAEP_MemberOnline_IdleInterval] DEFAULT ((10)) NOT NULL,
    [ClientIP]        VARCHAR (20)     NULL,
    [LoginedTime]     DATETIME         CONSTRAINT [DF_YAEP_MemberOnline_LoginedTime] DEFAULT (getutcdate()) NULL,
    [MemberName]      VARCHAR (100)    NULL,
    [Path]            VARCHAR (100)    NULL,
    [ApplicationName] VARCHAR (50)     NULL,
    [DeviceMode]      INT              CONSTRAINT [DF_YAEP_MemberOnline_DeviceMode] DEFAULT ((1)) NULL,
    CONSTRAINT [PK_YAEP_MemberOnline] PRIMARY KEY CLUSTERED ([Account] ASC) WITH (FILLFACTOR = 80)
);


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'識別編號', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_MemberOnline', @level2type = N'COLUMN', @level2name = N'Identification';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'可閒置間隔(分)', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_MemberOnline', @level2type = N'COLUMN', @level2name = N'IdleInterval';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'0 : Unknow
100 : Web
200 : Web Service
300 : Windows Application
400 : Windows Service
500 : Device Appp', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YAEP_MemberOnline', @level2type = N'COLUMN', @level2name = N'DeviceMode';

