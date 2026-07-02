-- =============================================
-- Author:		Willy
-- Create date: 2019/8/7
-- Description:	取得系統流水號
-- =============================================
CREATE PROCEDURE [dbo].[SP_Getsequence]
	@belongtoUID varchar(100),
	@belongtoTag varchar(100),
	@User varchar(50),
	@BatchCount int =null
AS
BEGIN
	SET NOCOUNT ON;
	DECLARE @_MAX int
	DECLARE @_i int
	DECLARE @Seq TABLE 
	(	
		UID	INT IDENTITY(1,1) PRIMARY KEY,
		Seq	int
	)
	declare @SequenceValue int
   SELECT @SequenceValue=SequenceValue FROM WMS_Sequence WHERE BelongToUID=@belongtoUID AND BelongToTag=@belongtoTag
   if @SequenceValue is null
	BEGIN
		IF @BatchCount is NULL
			BEGIN
				SET @SequenceValue=1
				INSERT INTO @Seq VALUES(@SequenceValue)
			END
        ELSE
			BEGIN
				SET @SequenceValue=@BatchCount
				SET @_MAX =@SequenceValue
				SET @_i =1
				WHILE (@_i<=@_MAX)
				BEGIN
					INSERT INTO @Seq VALUES(@_i)	
					Set @_i=@_i+1
				END
			END
		INSERT INTO WMS_Sequence(
			[UID]
      ,[BelongToUID]
      ,[BelongToTag]
      ,[SequenceValue]
      ,[CreatedBy]
      ,[CreatedOn]
      ,[ModifiedBy]
      ,[ModifiedOn]
		)VALUES(
			NEWID(),
			@belongtoUID,
			@belongtoTag,
			@SequenceValue,
			@User,
			GETUTCDATE(),
			@User,
			GETUTCDATE()
		)
	END
   ELSE
	BEGIN
		IF @BatchCount is NULL
		BEGIN
			 SET @SequenceValue=@SequenceValue+1
			 INSERT INTO @Seq VALUES(@SequenceValue)
		END
		ELSE
		BEGIN
				SET @_i =@SequenceValue+1
				SET @SequenceValue=@SequenceValue+@BatchCount
				SET @_MAX =@SequenceValue
				WHILE (@_i<=@_MAX)
				BEGIN
					INSERT INTO @Seq VALUES(@_i)	
					Set @_i=@_i+1
				END
		END
	    
		 UPDATE WMS_Sequence SET SequenceValue=@SequenceValue,ModifiedBy=@User,ModifiedOn=GETUTCDATE() 
		 WHERE BelongToUID=@belongtoUID AND BelongToTag=@belongtoTag
	END
	SELECT Seq FROM @Seq
END
