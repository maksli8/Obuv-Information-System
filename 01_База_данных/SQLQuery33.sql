SELECT
    z.IDЗаказа,
    z.IDКлиента,
    z.ДатаЗаказа,
    sz.Артикул,
    sz.IDРазмер,
    sz.Количество,
    sz.ЦенаНаМоментЗаказа
FROM dbo.Заказы z
LEFT JOIN dbo.СоставЗаказа sz
    ON z.IDЗаказа = sz.IDЗаказа
ORDER BY z.ДатаЗаказа DESC;