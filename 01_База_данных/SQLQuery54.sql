SELECT Артикул, SUM(Количество) AS Остаток
FROM dbo.Остатки
WHERE Артикул = 'PHOTO001'
GROUP BY Артикул;