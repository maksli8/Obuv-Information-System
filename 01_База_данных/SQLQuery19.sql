USE MyDatabase;
GO

SELECT *
FROM dbo.Пользователи;

SELECT
    name AS НазваниеТаблицы
FROM sys.tables
WHERE name IN (N'Роли', N'Пользователи');