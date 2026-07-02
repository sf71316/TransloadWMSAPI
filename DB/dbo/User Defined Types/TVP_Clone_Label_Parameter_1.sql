CREATE TYPE [dbo].[TVP_Clone_Label_Parameter] AS TABLE (
    [CreatedBy]         VARCHAR (50)     NOT NULL,
    [SourceBelongToUID] UNIQUEIDENTIFIER NOT NULL,
    [TargetBelongToUID] UNIQUEIDENTIFIER NOT NULL,
    PRIMARY KEY NONCLUSTERED ([TargetBelongToUID] ASC));

