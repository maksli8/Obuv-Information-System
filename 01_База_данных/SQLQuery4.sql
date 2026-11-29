USE MyDatabase;
GO

SELECT *
FROM dbo.Клиенты
WHERE ФИО IS NULL
   OR LTRIM(RTRIM(ФИО)) = '';