USE MyDatabase_Test;
GO

SELECT
    (SELECT COUNT(*) FROM dbo.Товары) AS Товары,
    (SELECT COUNT(*) FROM dbo.Остатки) AS Остатки,
    (SELECT COUNT(*) FROM dbo.Размеры) AS Размеры,
    (SELECT COUNT(*) FROM dbo.Клиенты) AS Клиенты,
    (SELECT COUNT(*) FROM dbo.Пользователи) AS Пользователи,
    (SELECT COUNT(*) FROM dbo.Роли) AS Роли,
    (SELECT COUNT(*) FROM dbo.Заказы) AS Заказы,
    (SELECT COUNT(*) FROM dbo.СоставЗаказа) AS СоставЗаказа;