INSERT INTO dbo.Клиенты (ФИО, Телефон, Email)
VALUES (
    N'Тестовый клиент',
    N'+79990000000',
    N'test@example.com'
);

SELECT
    IDКлиента,
    ФИО,
    Телефон,
    Email
FROM dbo.Клиенты;