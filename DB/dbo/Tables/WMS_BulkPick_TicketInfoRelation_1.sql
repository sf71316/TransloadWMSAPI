CREATE TABLE [dbo].[WMS_BulkPick_TicketInfoRelation] (
    [UID]           UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_BulkPickInfo_TickInfoRelation_UID] DEFAULT (newid()) NOT NULL,
    [ID]            NVARCHAR (100)   NOT NULL,
    [Type]          INT              NOT NULL,
    [Status]        INT              CONSTRAINT [DF_WMS_BulkPickInfo_TickInfoRelation_Status] DEFAULT ((100)) NOT NULL,
    [BulkPickUID]   UNIQUEIDENTIFIER NOT NULL,
    [TicketInfoUID] UNIQUEIDENTIFIER NOT NULL,
    [FromSlotUID]   UNIQUEIDENTIFIER NOT NULL,
    [ToSlotUID]     UNIQUEIDENTIFIER NOT NULL,
    [CreatedBy]     NVARCHAR (50)    NULL,
    [CreatedOn]     DATETIME         CONSTRAINT [DF_WMS_BulkPickInfo_TickInfoRelation_CreatedOn] DEFAULT (getdate()) NULL,
    [ModifiedBy]    NVARCHAR (50)    NULL,
    [ModifiedOn]    DATETIME         CONSTRAINT [DF_WMS_BulkPickInfo_TickInfoRelation_ModifiedOn] DEFAULT (getdate()) NULL,
    CONSTRAINT [PK_WMS_BulkPick_TicketInfoRelation] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_WMS_BulkPick_TicketInfoRelation_WMS_BulkPick] FOREIGN KEY ([BulkPickUID]) REFERENCES [dbo].[WMS_BulkPick] ([UID]) ON DELETE CASCADE NOT FOR REPLICATION
);


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'識別碼', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick_TicketInfoRelation', @level2type = N'COLUMN', @level2name = N'UID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'代碼', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick_TicketInfoRelation', @level2type = N'COLUMN', @level2name = N'ID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'分類', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick_TicketInfoRelation', @level2type = N'COLUMN', @level2name = N'Type';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'狀態, 預設 100
Void = 0
Active = 100', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick_TicketInfoRelation', @level2type = N'COLUMN', @level2name = N'Status';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'批次出貨單詳項識別碼', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick_TicketInfoRelation', @level2type = N'COLUMN', @level2name = N'BulkPickUID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'TicketInfo 識別碼', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick_TicketInfoRelation', @level2type = N'COLUMN', @level2name = N'TicketInfoUID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick_TicketInfoRelation', @level2type = N'COLUMN', @level2name = N'CreatedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick_TicketInfoRelation', @level2type = N'COLUMN', @level2name = N'CreatedOn';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick_TicketInfoRelation', @level2type = N'COLUMN', @level2name = N'ModifiedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick_TicketInfoRelation', @level2type = N'COLUMN', @level2name = N'ModifiedOn';

