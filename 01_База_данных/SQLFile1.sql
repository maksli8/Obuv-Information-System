USE MyDatabase;
GO

-- Таблица ролей
IF OBJECT_ID(N'dbo.Роли', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Роли
    (
        IDРоли TINYINT IDENTITY(1,1) PRIMARY KEY,
        Название NVARCHAR(30) NOT NULL UNIQUE,
        Описание NVARCHAR(200) NULL
    );
END;
GO

-- Добавляем необходимые роли
IF NOT EXISTS (SELECT 1 FROM dbo.Роли WHERE Название = N'Клиент')
    INSERT INTO dbo.Роли (Название, Описание)
    VALUES (N'Клиент', N'Просмотр каталога товаров');

IF NOT EXISTS (SELECT 1 FROM dbo.Роли WHERE Название = N'Менеджер')
    INSERT INTO dbo.Роли (Название, Описание)
    VALUES (N'Менеджер', N'Просмотр товаров и заказов');

IF NOT EXISTS (SELECT 1 FROM dbo.Роли WHERE Название = N'Администратор')
    INSERT INTO dbo.Роли (Название, Описание)
    VALUES (N'Администратор', N'Полное управление товарами и заказами');
GO

-- Таблица пользователей
IF OBJECT_ID(N'dbo.Пользователи', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Пользователи
    (
        IDПользователя INT IDENTITY(1,1) PRIMARY KEY,
        Логин NVARCHAR(50) NOT NULL UNIQUE,
        ХэшПароля NVARCHAR(255) NOT NULL,
        IDРоли TINYINT NOT NULL,
        IDКлиента INT NULL,
        Активен BIT NOT NULL DEFAULT 1,
        ДатаСоздания DATETIME2 NOT NULL DEFAULT SYSDATETIME(),

        FOREIGN KEY (IDРоли)
            REFERENCES dbo.Роли(IDРоли),

        FOREIGN KEY (IDКлиента)
            REFERENCES dbo.Клиенты(IDКлиента)
    );
END;
GO

-- Один клиент — одна учётная запись
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'UX_Пользователи_IDКлиента'
      AND object_id = OBJECT_ID(N'dbo.Пользователи')
)
BEGIN
    CREATE UNIQUE INDEX UX_Пользователи_IDКлиента
    ON dbo.Пользователи(IDКлиента)
    WHERE IDКлиента IS NOT NULL;
END;
GO

SELECT * FROM dbo.Роли;
GO

SELECT * FROM dbo.Пользователи;
GO