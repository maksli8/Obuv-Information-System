SELECT
    o.Артикул,
    r.Размер,
    o.Количество
FROM dbo.Остатки o
INNER JOIN dbo.Размеры r
    ON o.IDРазмер = r.IDРазмер
WHERE o.Артикул = N'F635R4'
  AND o.Количество > 0
ORDER BY r.Размер;