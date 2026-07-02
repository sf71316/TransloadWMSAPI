CREATE TABLE [dbo].[YAEP_Device_Info] (
    [UID]               UNIQUEIDENTIFIER CONSTRAINT [DF_YAEP_Device_Info_UID] DEFAULT (newid()) NOT NULL,
    [BelongTo]          UNIQUEIDENTIFIER NULL,
    [DeviceID]          VARCHAR (100)    NULL,
    [DeviceModel]       VARCHAR (100)    NULL,
    [OSVersion]         VARCHAR (100)    NULL,
    [OSType]            VARCHAR (100)    NULL,
    [NotificationToken] VARCHAR (500)    NULL,
    [Status]            INT              NOT NULL,
    [AppVersionCode]    VARCHAR (100)    NULL,
    [AppVersionName]    VARCHAR (100)    NULL,
    [CreatedBy]         VARCHAR (100)    NULL,
    [CreatedOn]         DATETIME         NULL,
    [ModifiedBy]        VARCHAR (100)    NULL,
    [ModifiedOn]        DATETIME         NULL,
    CONSTRAINT [PK_YAEP_Device_Info] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

