SELECT
    t.Артикул,
    t.Наименование,
    SUM(o.Количество) AS ОбщееКоличество
FROM dbo.Товары t
LEFT JOIN dbo.Остатки o
    ON o.Артикул = t.Артикул
GROUP BY t.Артикул, t.Наименование
HAVING COALESCE(SUM(o.Количество), 0) <= 3
ORDER BY ОбщееКоличество;