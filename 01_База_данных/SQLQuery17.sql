USE MyDatabase;
GO

SELECT
    Артикул,
    Наименование,
    ОбщееКоличество
FROM dbo.vw_КаталогОбуви
WHERE ОбщееКоличество <= 3;