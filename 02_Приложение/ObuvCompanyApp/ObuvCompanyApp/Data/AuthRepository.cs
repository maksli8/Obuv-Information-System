
using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Threading.Tasks;

namespace ObuvCompanyApp.Data
{
    public class AuthRepository
    {
        // Проверка наличия пользователей в базе
        public async Task<bool> HasAnyUsersAsync()
        {
            const string sql = @"
                SELECT CASE
                    WHEN EXISTS (
                        SELECT 1 FROM dbo.Пользователи
                    )
                    THEN 1
                    ELSE 0
                END;";

            await using var connection = Database.CreateConnection();
            await connection.OpenAsync();

            await using var command = new SqlCommand(sql, connection);

            var result = await command.ExecuteScalarAsync();

            return Convert.ToInt32(result) == 1;
        }

        // Авторизация пользователя
        public async Task<AuthenticatedUser?> AuthenticateAsync(
            string login,
            string password)
        {
            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrEmpty(password))
                return null;

            const string sql = @"
                SELECT TOP (1)
                    p.IDПользователя,
                    p.Логин,
                    p.ХэшПароля,
                    r.Название,
                    p.IDКлиента
                FROM dbo.Пользователи p
                INNER JOIN dbo.Роли r
                    ON p.IDРоли = r.IDРоли
                WHERE p.Логин = @Login
                  AND p.Активен = 1;";

            await using var connection = Database.CreateConnection();
            await connection.OpenAsync();

            await using var command = new SqlCommand(sql, connection);

            command.Parameters.Add(
                "@Login",
                SqlDbType.NVarChar,
                50
            ).Value = login.Trim();

            await using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return null;

            string storedHash = reader.GetString(2);

            if (!PasswordHasher.VerifyPassword(password, storedHash))
                return null;

            return new AuthenticatedUser(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetInt32(4)
            );
        }

        // Создание первоначального администратора
        public async Task<bool> CreateInitialAdminAsync(
            string login,
            string password)
        {
            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password))
            {
                throw new ArgumentException(
                    "Введите логин и пароль.");
            }

            login = login.Trim();

            if (login.Length > 50)
            {
                throw new ArgumentException(
                    "Логин не должен превышать 50 символов.");
            }

            if (password.Length < 10)
            {
                throw new ArgumentException(
                    "Пароль должен содержать минимум 10 символов.");
            }

            string passwordHash =
                PasswordHasher.HashPassword(password);

            const string sql = @"
                IF EXISTS (
                    SELECT 1
                    FROM dbo.Пользователи WITH (UPDLOCK, HOLDLOCK)
                )
                BEGIN
                    SELECT CAST(0 AS int);
                END
                ELSE
                BEGIN
                    INSERT INTO dbo.Пользователи
                    (
                        Логин,
                        ХэшПароля,
                        IDРоли,
                        IDКлиента,
                        Активен,
                        ДатаСоздания
                    )
                    VALUES
                    (
                        @Login,
                        @Hash,
                        3,
                        NULL,
                        1,
                        SYSDATETIME()
                    );

                    SELECT CAST(1 AS int);
                END;";

            await using var connection = Database.CreateConnection();
            await connection.OpenAsync();

            using var transaction =
                connection.BeginTransaction(IsolationLevel.Serializable);

            try
            {
                await using var command = new SqlCommand(
                    sql,
                    connection,
                    transaction);

                command.Parameters.Add(
                    "@Login",
                    SqlDbType.NVarChar,
                    50
                ).Value = login;

                command.Parameters.Add(
                    "@Hash",
                    SqlDbType.NVarChar,
                    255
                ).Value = passwordHash;

                var result = await command.ExecuteScalarAsync();

                await transaction.CommitAsync();

                return Convert.ToInt32(result) == 1;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }

    // Данные авторизованного пользователя
    public record AuthenticatedUser(
        int UserId,
        string Login,
        string Role,
        int? ClientId
    );
}
