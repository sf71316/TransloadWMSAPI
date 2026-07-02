CREATE TABLE [dbo].[WMS_PayLoad_backup_20211125] (
    [UID]                UNIQUEIDENTIFIER NOT NULL,
    [ID]                 NVARCHAR (100)   NULL,
    [Name]               NVARCHAR (100)   NULL,
    [Type]               INT              NULL,
    [PODUID]             UNIQUEIDENTIFIER NOT NULL,
    [SlotUID]            UNIQUEIDENTIFIER NOT NULL,
    [VesselUID]          UNIQUEIDENTIFIER NOT NULL,
    [ItemUID]            UNIQUEIDENTIFIER NOT NULL,
    [Quantity]           INT              NOT NULL,
    [OriginalPayloadUID] UNIQUEIDENTIFIER NULL,
    [PackageUID]         UNIQUEIDENTIFIER NULL,
    [VolumeLimit]        DECIMAL (18, 4)  NULL,
    [WeightLimit]        DECIMAL (18, 4)  NULL,
    [Status]             INT              NOT NULL,
    [Description]        NVARCHAR (1000)  NULL,
    [CreatedBy]          VARCHAR (50)     NULL,
    [CreatedOn]          DATETIME         NULL,
    [ModifiedBy]         VARCHAR (50)     NULL,
    [ModifiedOn]         DATETIME         NULL
);

