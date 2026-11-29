USE MyDatabase;
GO

SELECT
    name AS Столбец,
    is_identity AS АвтоНумерация,
    is_nullable AS ДопускаетNULL
FROM sys.columns
WHERE object_id = OBJECT_ID(N'dbo.Пользователи');