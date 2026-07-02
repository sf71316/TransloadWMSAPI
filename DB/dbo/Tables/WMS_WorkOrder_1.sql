CREATE TABLE [dbo].[WMS_WorkOrder] (
    [UID]         UNIQUEIDENTIFIER NOT NULL,
    [ID]          NVARCHAR (100)   NULL,
    [Name]        NVARCHAR (100)   NULL,
    [ManifestUID] UNIQUEIDENTIFIER NOT NULL,
    [VesselUID]   UNIQUEIDENTIFIER NOT NULL,
    [Status]      INT              NOT NULL,
    [Type]        INT              NOT NULL,
    [CreatedBy]   VARCHAR (50)     NULL,
    [CreatedOn]   DATETIME         CONSTRAINT [DF_WMS_WorkOrder_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]  VARCHAR (50)     NULL,
    [ModifiedOn]  DATETIME         CONSTRAINT [DF_WMS_WorkOrder_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_WorkOrder] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);


GO
CREATE NONCLUSTERED INDEX [IX_WorkOrder_Common]
    ON [dbo].[WMS_WorkOrder]([UID] ASC, [ManifestUID] ASC)
    INCLUDE([VesselUID], [ID], [Name], [Type]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);


GO
CREATE NONCLUSTERED INDEX [IX_WMS_WorkOrder_GetManifestStatus]
    ON [dbo].[WMS_WorkOrder]([VesselUID] ASC, [Status] ASC)
    INCLUDE([UID]) WHERE ([Status]>(0)) WITH (FILLFACTOR = 80);

