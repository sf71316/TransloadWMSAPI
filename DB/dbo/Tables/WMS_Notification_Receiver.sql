CREATE TABLE [dbo].[WMS_Notification_Receiver] (
    [UID]            UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Notification_Receiver_UID] DEFAULT (newid()) NOT NULL,
    [BelongToUID]    UNIQUEIDENTIFIER NOT NULL,
    [ReceiverSecret] NVARCHAR (500)   NOT NULL,
    [ReceiverUrl]    NVARCHAR (500)   NOT NULL,
    [Status]         BIT              NOT NULL,
    CONSTRAINT [PK_WMS_Notification_Receiver] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

