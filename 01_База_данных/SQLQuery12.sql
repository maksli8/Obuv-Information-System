USE MyDatabase;
GO

CREATE OR ALTER VIEW dbo.vw_КаталогОбуви
AS
SELECT
    t.Артикул,
    t.Наименование,
    t.Категория,
    t.Производитель,
    t.Цена,
    t.Скидка,
    COALESCE(o.ОбщееКоличество, 0) AS ОбщееКоличество,
    CASE
        WHEN COALESCE(o.ОбщееКоличество, 0) > 5
        THEN N'много'
        ELSE N'мало'
    END AS Наличие
FROM dbo.Товары t
OUTER APPLY (
    SELECT SUM(Количество) AS ОбщееКоличество
    FROM dbo.Остатки
    WHERE Артикул = t.Артикул
) o;