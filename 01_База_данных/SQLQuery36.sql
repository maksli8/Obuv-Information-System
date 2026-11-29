SELECT
    COLUMNPROPERTY(
        OBJECT_ID(N'dbo.Клиенты'),
        N'IDКлиента',
        'IsIdentity'
    ) AS [Автонумерация IDКлиента];