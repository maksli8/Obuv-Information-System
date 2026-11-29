SELECT DISTINCT
    t.Артикул,
    t.Наименование,
    z.IDЗаказа,
    z.ДатаЗаказа
FROM dbo.Товары t
INNER JOIN dbo.СоставЗаказа s
    ON s.Артикул = t.Артикул
INNER JOIN dbo.Заказы z
    ON z.IDЗаказа = s.IDЗаказа
ORDER BY z.IDЗаказа;