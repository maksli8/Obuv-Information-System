USE MyDatabase;
GO

SET NOCOUNT ON;

DECLARE
    @Table SYSNAME,
    @Schema SYSNAME,
    @SQL NVARCHAR(MAX),
    @Columns NVARCHAR(MAX),
    @ValueExpr NVARCHAR(MAX),
    @Col SYSNAME,
    @Type SYSNAME,
    @IsIdentity BIT,
    @Expr NVARCHAR(MAX);

CREATE TABLE #Result
(
    ID INT IDENTITY(1,1),
    ScriptLine NVARCHAR(MAX)
);

DECLARE TablesCursor CURSOR LOCAL FAST_FORWARD FOR
SELECT s.name, t.name
FROM sys.tables t
JOIN sys.schemas s ON s.schema_id = t.schema_id
WHERE t.is_ms_shipped = 0
  AND t.name <> 'sysdiagrams'
ORDER BY CASE t.name
    WHEN N'Роли' THEN 1
    WHEN N'Клиенты' THEN 2
    WHEN N'Размеры' THEN 3
    WHEN N'Товары' THEN 4
    WHEN N'Пользователи' THEN 5
    WHEN N'Остатки' THEN 6
    WHEN N'Заказы' THEN 7
    WHEN N'СоставЗаказа' THEN 8
    ELSE 9
END;

OPEN TablesCursor;

FETCH NEXT FROM TablesCursor INTO @Schema, @Table;

WHILE @@FETCH_STATUS = 0
BEGIN
    SET @Columns = N'';
    SET @ValueExpr = N'';

    SELECT @IsIdentity =
        CASE WHEN EXISTS
        (
            SELECT 1
            FROM sys.columns c
            JOIN sys.tables t ON t.object_id = c.object_id
            JOIN sys.schemas s ON s.schema_id = t.schema_id
            WHERE s.name = @Schema
              AND t.name = @Table
              AND c.is_identity = 1
        )
        THEN 1 ELSE 0 END;

    DECLARE ColCursor CURSOR LOCAL FAST_FORWARD FOR
    SELECT c.name, ty.name
    FROM sys.columns c
    JOIN sys.tables t ON t.object_id = c.object_id
    JOIN sys.schemas s ON s.schema_id = t.schema_id
    JOIN sys.types ty ON ty.user_type_id = c.user_type_id
    WHERE s.name = @Schema
      AND t.name = @Table
      AND c.is_computed = 0
      AND c.system_type_id <> 189
    ORDER BY c.column_id;

    OPEN ColCursor;

    FETCH NEXT FROM ColCursor INTO @Col, @Type;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @Columns =
            @Columns
            + CASE WHEN @Columns = N'' THEN N'' ELSE N',' END
            + QUOTENAME(@Col);

        SET @Expr =
        CASE
            WHEN @Type IN ('varchar','nvarchar','char','nchar','text','ntext')
            THEN
                N'CASE WHEN ' + QUOTENAME(@Col) +
                N' IS NULL THEN N''NULL'' ELSE N''N''+NCHAR(39)+REPLACE(CONVERT(NVARCHAR(MAX),' +
                QUOTENAME(@Col) +
                N'),NCHAR(39),NCHAR(39)+NCHAR(39))+NCHAR(39) END'

            WHEN @Type IN ('binary','varbinary','image')
            THEN
                N'CASE WHEN ' + QUOTENAME(@Col) +
                N' IS NULL THEN N''NULL'' ELSE N''0x''+CONVERT(VARCHAR(MAX),' +
                QUOTENAME(@Col) + N',2) END'

            WHEN @Type IN ('date','datetime','datetime2','smalldatetime','datetimeoffset','time')
            THEN
                N'CASE WHEN ' + QUOTENAME(@Col) +
                N' IS NULL THEN N''NULL'' ELSE NCHAR(39)+CONVERT(NVARCHAR(40),' +
                QUOTENAME(@Col) + N',126)+NCHAR(39) END'

            WHEN @Type = 'uniqueidentifier'
            THEN
                N'CASE WHEN ' + QUOTENAME(@Col) +
                N' IS NULL THEN N''NULL'' ELSE NCHAR(39)+CONVERT(NVARCHAR(36),' +
                QUOTENAME(@Col) + N')+NCHAR(39) END'

            ELSE
                N'CASE WHEN ' + QUOTENAME(@Col) +
                N' IS NULL THEN N''NULL'' ELSE CONVERT(NVARCHAR(MAX),' +
                QUOTENAME(@Col) + N') END'
        END;

        SET @ValueExpr =
            @ValueExpr
            + CASE WHEN @ValueExpr = N'' THEN N'' ELSE N' + N'','' + ' END
            + @Expr;

        FETCH NEXT FROM ColCursor INTO @Col, @Type;
    END;

    CLOSE ColCursor;
    DEALLOCATE ColCursor;

    INSERT INTO #Result(ScriptLine)
    VALUES(N'-- Таблица ' + QUOTENAME(@Schema) + N'.' + QUOTENAME(@Table));

    IF @IsIdentity = 1
        INSERT INTO #Result(ScriptLine)
        VALUES(N'SET IDENTITY_INSERT ' + QUOTENAME(@Schema) + N'.' + QUOTENAME(@Table) + N' ON;');

    SET @SQL =
        N'INSERT INTO #Result(ScriptLine)
        SELECT N''INSERT INTO ' + QUOTENAME(@Schema) + N'.' + QUOTENAME(@Table)
        + N' (' + @Columns + N') VALUES ('' + '
        + @ValueExpr + N' + N'');''
        FROM ' + QUOTENAME(@Schema) + N'.' + QUOTENAME(@Table) + N';';

    EXEC sys.sp_executesql @SQL;

    IF @IsIdentity = 1
        INSERT INTO #Result(ScriptLine)
        VALUES(N'SET IDENTITY_INSERT ' + QUOTENAME(@Schema) + N'.' + QUOTENAME(@Table) + N' OFF;');

    INSERT INTO #Result(ScriptLine) VALUES(N'');

    FETCH NEXT FROM TablesCursor INTO @Schema, @Table;
END;

CLOSE TablesCursor;
DEALLOCATE TablesCursor;

SELECT ScriptLine
FROM #Result
ORDER BY ID;