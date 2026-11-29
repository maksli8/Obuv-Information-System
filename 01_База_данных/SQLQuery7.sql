USE MyDatabase;
GO

SELECT z.IDЗаказа
FROM dbo.Заказы z
LEFT JOIN dbo.СоставЗаказа s
    ON z.IDЗаказа = s.IDЗаказа
WHERE s.IDЗаказа IS NULL;