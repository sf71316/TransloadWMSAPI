CREATE TABLE [dbo].[WMS_BulkPick_WorkOrderPayloadRelation] (
    [UID]                         UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_BulkPick_WorkOrderPayloadRelation_UID] DEFAULT (newid()) NOT NULL,
    [BulkPickWorkOrderPayloadUID] UNIQUEIDENTIFIER NOT NULL,
    [OriginalWorkOrderPayloadUID] UNIQUEIDENTIFIER NOT NULL,
    [Status]                      INT              NOT NULL,
    CONSTRAINT [PK_WMS_BulkPick_WorkOrderPayloadRelation] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

