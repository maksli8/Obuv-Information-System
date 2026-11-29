USE MyDatabase;
GO

CREATE OR ALTER VIEW dbo.vw_КаталогОбуви
AS
SELECT
    t.Артикул,
    t.Наименование,
    t.Категория,
    t.Производитель,
    t.Состав,
    t.Фото,
    t.Цена,
    d.СкидкаДляКаталога,
    COALESCE(o.ОбщееКоличество, 0) AS ОбщееКоличество,

    CASE
        WHEN COALESCE(o.ОбщееКоличество, 0) > 5
        THEN N'много'
        ELSE N'мало'
    END AS Наличие,

    CAST(
        ROUND(
            t.Цена * (100.0 - d.СкидкаДляКаталога) / 100.0,
            2
        ) AS decimal(10,2)
    ) AS ЦенаСоСкидкой

FROM dbo.Товары t

OUTER APPLY (
    SELECT SUM(Количество) AS ОбщееКоличество
    FROM dbo.Остатки
    WHERE Артикул = t.Артикул
) o

CROSS APPLY (
    SELECT
        CASE
            WHEN EXISTS (
                SELECT 1
                FROM dbo.СоставЗаказа s
                INNER JOIN dbo.Заказы z
                    ON z.IDЗаказа = s.IDЗаказа
                WHERE s.Артикул = t.Артикул
                  AND z.ДатаЗаказа >= DATEADD(
                      MONTH, DATEDIFF(MONTH, 0, GETDATE()) - 1, 0
                  )
                  AND z.ДатаЗаказа < DATEADD(
                      MONTH, DATEDIFF(MONTH, 0, GETDATE()), 0
                  )
            )
            THEN COALESCE(t.Скидка, 0)
            ELSE 25
        END AS СкидкаДляКаталога
) d;
GO

SELECT TOP (5) *
FROM dbo.vw_КаталогОбуви;