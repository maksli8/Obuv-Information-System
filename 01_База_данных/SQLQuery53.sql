UPDATE dbo.Остатки
SET Количество = 2
WHERE Артикул = 'PHOTO001'
  AND IDРазмер = (
      SELECT TOP 1 IDРазмер
      FROM dbo.Размеры
      ORDER BY IDРазмер
  );