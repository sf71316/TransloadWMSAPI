CREATE TABLE [dbo].[WMS_ShipMethod] (
    [UID]         UNIQUEIDENTIFIER CONSTRAINT [DF_WMS_ShipMethod_UID] DEFAULT (newid()) NOT NULL,
    [PartyUID]    UNIQUEIDENTIFIER NOT NULL,
    [Type]        INT              NOT NULL,
    [MethodName]  VARCHAR (300)    NULL,
    [MethodValue] VARCHAR (300)    NULL,
    [IsSignature] BIT              NULL,
    [Status]      INT              NOT NULL,
    [CreatedBy]   VARCHAR (50)     NULL,
    [CreatedOn]   DATETIME         CONSTRAINT [DF_WMS_ShipMethod_CreatedOn] DEFAULT (getutcdate()) NULL,
    [ModifiedBy]  VARCHAR (50)     NULL,
    [ModifiedOn]  DATETIME         CONSTRAINT [DF_WMS_ShipMethod_ModifiedOn] DEFAULT (getutcdate()) NULL,
    CONSTRAINT [PK_WMS_ShipMethod] PRIMARY KEY CLUSTERED ([UID] ASC) WITH (FILLFACTOR = 80)
);

