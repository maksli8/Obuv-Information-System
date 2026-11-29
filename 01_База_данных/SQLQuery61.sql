SELECT
    t.name AS Таблица,
    c.name AS Столбец,
    ty.name AS ТипДанных,
    c.is_identity AS Автонумерация
FROM sys.tables t
JOIN sys.columns c ON t.object_id = c.object_id
JOIN sys.types ty ON c.user_type_id = ty.user_type_id
WHERE t.is_ms_shipped = 0
ORDER BY t.name, c.column_id;