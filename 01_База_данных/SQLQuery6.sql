USE MyDatabase;
GO

SELECT *
FROM dbo.Товары
WHERE Наименование IS NULL
   OR LTRIM(RTRIM(Наименование)) = '';