USE MyDatabase;
GO

SELECT
    fk.name AS ИмяСвязи,
    OBJECT_NAME(fk.parent_object_id) AS Таблица,
    COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS Поле,
    OBJECT_NAME(fk.referenced_object_id) AS СвязаннаяТаблица,
    COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) AS СвязанноеПоле
FROM sys.foreign_keys fk
JOIN sys.foreign_key_columns fkc
    ON fk.object_id = fkc.constraint_object_id
WHERE OBJECT_NAME(fk.parent_object_id) = N'Пользователи';