CREATE TABLE [dbo].[WMS_Notification_Task] (
    [UID]            UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Notification_Task_UID] DEFAULT (newid()) NOT NULL,
    [TicketInfoUID]  UNIQUEIDENTIFIER NOT NULL,
    [Message]        NVARCHAR (MAX)   NOT NULL,
    [ReceiverSecret] NVARCHAR (500)   NOT NULL,
    [ReceiverUrl]    NVARCHAR (500)   NOT NULL,
    [EventName]      NVARCHAR (100)   NOT NULL,
    [RefNo]          NVARCHAR (100)   NOT NULL,
    [Status]         INT              NOT NULL,
    [RetryCount]     INT              NOT NULL,
    [CreatedOn]      DATETIME         CONSTRAINT [DF_WMS_Notification_Task_CreatedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_Notification_Task] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_Notification_Task_Common]
    ON [dbo].[WMS_Notification_Task]([Status] ASC, [RetryCount] ASC)
    INCLUDE([UID], [TicketInfoUID], [Message], [ReceiverSecret], [ReceiverUrl], [EventName], [RefNo], [CreatedOn]) WITH (FILLFACTOR = 80);

