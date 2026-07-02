CREATE TABLE [dbo].[WMS_Replicationlog] (
    [UID]          UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_Replicationlog_UID] DEFAULT (newid()) NOT NULL,
    [ReplicateUID] UNIQUEIDENTIFIER NOT NULL,
    [Action]       INT              NOT NULL,
    [Operate]      INT              NOT NULL,
    [ItemUID]      UNIQUEIDENTIFIER NOT NULL,
    [Quantity]     INT              NOT NULL,
    [OriginalData] NVARCHAR (MAX)   NOT NULL,
    [BelongToUID]  UNIQUEIDENTIFIER NULL,
    [IsComplete]   BIT              NOT NULL,
    [CreatedOn]    DATETIME         CONSTRAINT [DF_WMS_ReplicationLog_CreatedOn] DEFAULT (getdate()) NULL,
    [CreatedBy]    VARCHAR (50)     NOT NULL,
    CONSTRAINT [PK_WMS_ReplicationLog] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

