SELECT
    r.IDРазмер,
    s.Размер,
    r.Количество
FROM dbo.Остатки r
JOIN dbo.Размеры s ON s.IDРазмер = r.IDРазмер
WHERE r.Артикул = 'PHOTO001'
ORDER BY s.Размер;