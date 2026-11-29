USE MyDatabase;
GO

SELECT
    r.Название AS Роль,
    COUNT(p.IDПользователя) AS КоличествоПользователей
FROM dbo.Роли r
LEFT JOIN dbo.Пользователи p
    ON p.IDРоли = r.IDРоли
GROUP BY r.Название
ORDER BY r.Название;