
-- FUNCTION GetKeyListTable
-- DROP FUNCTION GetKeyListTable
-- SELECT KeyID AS LOC FROM dbo.GetKeyListTable('1, 2, 3, 4, 5')
CREATE FUNCTION [dbo].[GetKeyListTable]
(
	@KeyList VARCHAR(max)
)
RETURNS 
@ParsedList TABLE (KeyID VARCHAR(50) 
INDEX IX1 CLUSTERED
)
AS
BEGIN
	DECLARE @KeyID VARCHAR(50), @Pos INT

	SET @KeyList = LTRIM(RTRIM(@KeyList))+ ','
	SET @Pos = CHARINDEX(',', @KeyList, 1)

	IF REPLACE(@KeyList, ',', '') <> ''
	BEGIN
		WHILE @Pos > 0
		BEGIN
			SET @KeyID = LTRIM(RTRIM(LEFT(@KeyList, @Pos - 1)))
			IF @KeyID <> ''
			BEGIN
				INSERT INTO @ParsedList (KeyID) VALUES (@KeyID) 
			END
			SET @KeyList = RIGHT(@KeyList, LEN(@KeyList) - @Pos)
			SET @Pos = CHARINDEX(',', @KeyList, 1)
		END
	END	
	RETURN 
END
