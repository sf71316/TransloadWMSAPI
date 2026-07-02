CREATE TABLE [dbo].[VirtualItem_Detector_History] (
    [UID]          UNIQUEIDENTIFIER CONSTRAINT [DF_VirtualItem_Detector_History_UID] DEFAULT (newid()) NOT NULL,
    [Name]         VARCHAR (100)    NULL,
    [ParentItemNo] VARCHAR (100)    NULL,
    [Slot]         VARCHAR (20)     NULL,
    [diff]         INT              NULL,
    [TriggerGroup] UNIQUEIDENTIFIER NULL,
    [TriggerDate]  DATETIME         CONSTRAINT [DF_VirtualItem_Detector_History_TriggerDate] DEFAULT (getdate()) NOT NULL,
    CONSTRAINT [PK_VirtualItem_Detector_History] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

