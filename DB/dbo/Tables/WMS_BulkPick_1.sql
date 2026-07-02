CREATE TABLE [dbo].[WMS_BulkPick] (
    [UID]        UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_BulkPick_UID] DEFAULT (newid()) NOT NULL,
    [ID]         NVARCHAR (100)   NOT NULL,
    [Type]       INT              CONSTRAINT [DF_WMS_BulkPick_Type] DEFAULT ((100)) NOT NULL,
    [Status]     INT              CONSTRAINT [DF_WMS_BulkPick_Status] DEFAULT ((100)) NOT NULL,
    [Name]       NVARCHAR (100)   NULL,
    [PartyName]  NVARCHAR (100)   NULL,
    [TicketUID]  UNIQUEIDENTIFIER NOT NULL,
    [CreatedBy]  NVARCHAR (50)    NULL,
    [CreatedOn]  DATETIME         CONSTRAINT [DF_WMS_BulkPick_CreatedOn] DEFAULT (getdate()) NULL,
    [ModifiedBy] NVARCHAR (50)    NULL,
    [ModifiedOn] DATETIME         CONSTRAINT [DF_WMS_BulkPick_ModifiedOn] DEFAULT (getdate()) NULL,
    CONSTRAINT [PK_WMS_BulkPick] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'識別碼', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick', @level2type = N'COLUMN', @level2name = N'UID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'代碼', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick', @level2type = N'COLUMN', @level2name = N'ID';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'分類', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick', @level2type = N'COLUMN', @level2name = N'Type';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'狀態, 預設 100
Void = 0
Open= 100
Processing=200
Complete=300', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick', @level2type = N'COLUMN', @level2name = N'Status';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'名稱', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick', @level2type = N'COLUMN', @level2name = N'Name';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'客戶名稱', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick', @level2type = N'COLUMN', @level2name = N'PartyName';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick', @level2type = N'COLUMN', @level2name = N'CreatedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'建立日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick', @level2type = N'COLUMN', @level2name = N'CreatedOn';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動者', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick', @level2type = N'COLUMN', @level2name = N'ModifiedBy';


GO
EXECUTE sp_addextendedproperty @name = N'MS_Description', @value = N'異動日期', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'WMS_BulkPick', @level2type = N'COLUMN', @level2name = N'ModifiedOn';

