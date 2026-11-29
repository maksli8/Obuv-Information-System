USE [MyDatabase];
GO

SET NOCOUNT ON;

IF OBJECT_ID('tempdb..#Export') IS NOT NULL DROP TABLE #Export;
CREATE TABLE #Export (ID INT IDENTITY(1,1), ScriptText NVARCHAR(MAX));

DECLARE @Table SYSNAME, @Schema SYSNAME;
DECLARE @SQL NVARCHAR(MAX), @Columns NVARCHAR(MAX), @Values NVARCHAR(MAX);
DECLARE @Identity BIT, @TableName NVARCHAR(300);

DECLARE TablesCursor CURSOR FOR
SELECT s.name, t.name
FROM sys.tables t
JOIN sys.schemas s ON s.schema_id = t.schema_id
WHERE t.is_ms_shipped = 0
  AND t.name <> 'sysdiagrams'
ORDER BY t.name;

OPEN TablesCursor;
FETCH NEXT FROM TablesCursor INTO @Schema, @Table;

WHILE @@FETCH_STATUS = 0
BEGIN
    SET @TableName = QUOTENAME(@Schema) + N'.' + QUOTENAME(@Table);

    SELECT @Identity = CASE WHEN EXISTS (
        SELECT 1 FROM sys.columns c
        JOIN sys.tables t ON t.object_id = c.object_id
        JOIN sys.schemas s ON s.schema_id = t.schema_id
        WHERE s.name = @Schema AND t.name = @Table
          AND c.is_identity = 1
    ) THEN 1 ELSE 0 END;

    SELECT @Columns = STRING_AGG(
        CAST(QUOTENAME(c.name) AS NVARCHAR(MAX)), N','
    ) WITHIN GROUP (ORDER BY c.column_id)
    FROM sys.columns c
    JOIN sys.tables t ON t.object_id = c.object_id
    JOIN sys.schemas s ON s.schema_id = t.schema_id
    WHERE s.name = @Schema AND t.name = @Table
      AND c.is_computed = 0
      AND c.system_type_id <> 189;

    SELECT @Values = STRING_AGG(
        CAST(
            CASE
                WHEN ty.name IN ('binary','varbinary','image')
                    THEN N'CASE WHEN ' + QUOTENAME(c.name) +
                         N' IS NULL THEN N''NULL'' ELSE N''0x'' + CONVERT(NVARCHAR(MAX),' +
                         QUOTENAME(c.name) + N',2) END'
                WHEN ty.name IN ('nvarchar','nchar','varchar','char','text','ntext')
                    THEN N'CASE WHEN ' + QUOTENAME(c.name) +
                         N' IS NULL THEN N''NULL'' ELSE N''N'''''' + REPLACE(CONVERT(NVARCHAR(MAX),' +
                         QUOTENAME(c.name) + N'),N'''''''',N'''''''''''') + N'''''''' END'
                WHEN ty.name = 'uniqueidentifier'
                    THEN N'CASE WHEN ' + QUOTENAME(c.name) +
                         N' IS NULL THEN N''NULL'' ELSE N'''''' + CONVERT(NVARCHAR(36),' +
                         QUOTENAME(c.name) + N') + N'''''' END'
                WHEN ty.name IN ('date','datetime','datetime2','smalldatetime','datetimeoffset','time')
                    THEN N'CASE WHEN ' + QUOTENAME(c.name) +
                         N' IS NULL THEN N''NULL'' ELSE N'''''' + CONVERT(NVARCHAR(40),' +
                         QUOTENAME(c.name) + N',126) + N'''''' END'
                ELSE
                    N'CASE WHEN ' + QUOTENAME(c.name) +
                    N' IS NULL THEN N''NULL'' ELSE CONVERT(NVARCHAR(MAX),' +
                    QUOTENAME(c.name) + N') END'
            END AS NVARCHAR(MAX)
        ), N' + N'','' + '
    ) WITHIN GROUP (ORDER BY c.column_id)
    FROM sys.columns c
    JOIN sys.tables t ON t.object_id = c.object_id
    JOIN sys.schemas s ON s.schema_id = t.schema_id
    JOIN sys.types ty ON ty.user_type_id = c.user_type_id
    WHERE s.name = @Schema AND t.name = @Table
      AND c.is_computed = 0
      AND c.system_type_id <> 189;

    IF @Columns IS NOT NULL AND @Values IS NOT NULL
    BEGIN
        INSERT INTO #Export(ScriptText)
        VALUES (N'-- Таблица ' + @TableName);

        IF @Identity = 1
            INSERT INTO #Export(ScriptText)
            VALUES (N'SET IDENTITY_INSERT ' + @TableName + N' ON;');

        SET @SQL = N'
        INSERT INTO #Export(ScriptText)
        SELECT N''INSERT INTO ' + @TableName + N' (' + @Columns +
        N') VALUES ('' + ' + @Values + N' + N'');''
        FROM ' + @TableName + N';';

        EXEC sp_executesql @SQL;

        IF @Identity = 1
            INSERT INTO #Export(ScriptText)
            VALUES (N'SET IDENTITY_INSERT ' + @TableName + N' OFF;');

        INSERT INTO #Export(ScriptText) VALUES (N'');
    END;

    FETCH NEXT FROM TablesCursor INTO @Schema, @Table;
END;

CLOSE TablesCursor;
DEALLOCATE TablesCursor;

SELECT ScriptText
FROM #Export
ORDER BY ID;