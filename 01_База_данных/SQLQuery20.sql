USE MyDatabase;
GO

SELECT
    name AS ВнешнийКлюч,
    OBJECT_NAME(parent_object_id) AS Таблица,
    OBJECT_NAME(referenced_object_id) AS СвязаннаяТаблица
FROM sys.foreign_keys
WHERE parent_object_id = OBJECT_ID(N'dbo.Пользователи');