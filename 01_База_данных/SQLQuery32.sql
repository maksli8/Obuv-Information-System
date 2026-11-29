SELECT
    fk.name AS [Внешний ключ],
    OBJECT_NAME(fk.parent_object_id) AS [Таблица],
    COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS [Столбец],
    OBJECT_NAME(fk.referenced_object_id) AS [Связанная таблица],
    COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) AS [Связанный столбец]
FROM sys.foreign_keys fk
INNER JOIN sys.foreign_key_columns fkc
    ON fk.object_id = fkc.constraint_object_id
WHERE OBJECT_NAME(fk.parent_object_id)
    IN (N'Заказы', N'СоставЗаказа')
ORDER BY [Таблица];