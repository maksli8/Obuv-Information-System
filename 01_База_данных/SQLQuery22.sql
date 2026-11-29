USE MyDatabase;
GO

-- Проверяем роли
SELECT *
FROM dbo.Роли;

-- Проверяем структуру пользователей
SELECT
    COLUMN_NAME,
    DATA_TYPE,
    CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = N'Пользователи';