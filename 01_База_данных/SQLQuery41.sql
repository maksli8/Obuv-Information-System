BEGIN TRANSACTION;

DECLARE @IDЗаказа INT;

INSERT INTO dbo.Заказы (IDКлиента, ДатаЗаказа)
VALUES (1, SYSDATETIME());

SET @IDЗаказа = SCOPE_IDENTITY();

INSERT INTO dbo.СоставЗаказа
    (IDЗаказа, Артикул, IDРазмер, Количество, ЦенаНаМоментЗаказа)
VALUES
    (@IDЗаказа, N'F635R4', 7, 1, 3244.00);

COMMIT TRANSACTION;

SELECT
    @IDЗаказа AS [Созданный заказ];