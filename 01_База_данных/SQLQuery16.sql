USE MyDatabase;
GO

SELECT
    COUNT(*) AS ВсегоЗаказов,
    COUNT(DISTINCT s.Артикул) AS ТоваровСЗаказами
FROM dbo.Заказы z
INNER JOIN dbo.СоставЗаказа s
    ON z.IDЗаказа = s.IDЗаказа
WHERE z.ДатаЗаказа >= '20261001'
  AND z.ДатаЗаказа < '20261101';