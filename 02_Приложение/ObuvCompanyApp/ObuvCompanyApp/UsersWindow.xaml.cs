
using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using ObuvCompanyApp.Data;

namespace ObuvCompanyApp
{
    public partial class UsersWindow : Window
    {
        public UsersWindow()
        {
            InitializeComponent();

            RoleComboBox.SelectedIndex = 0;
            UpdateClientFields();
        }

        // Переключение роли пользователя
        private void RoleComboBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            UpdateClientFields();
        }

        // Отображение полей клиента
        private void UpdateClientFields()
        {
            if (ClientFieldsPanel == null || RoleComboBox == null)
                return;

            ClientFieldsPanel.Visibility =
                RoleComboBox.SelectedItem is ComboBoxItem item &&
                item.Tag?.ToString() == "1"
                    ? Visibility.Visible
                    : Visibility.Collapsed;
        }

        // Создание пользователя
        private async void CreateUserButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordInput.Password;

            if (string.IsNullOrWhiteSpace(login))
            {
                MessageBox.Show("Введите логин.");
                return;
            }

            if (login.Length > 50)
            {
                MessageBox.Show("Логин не должен превышать 50 символов.");
                return;
            }

            if (string.IsNullOrWhiteSpace(password) ||
                password.Length < 10)
            {
                MessageBox.Show(
                    "Пароль должен содержать минимум 10 символов.");
                return;
            }

            if (RoleComboBox.SelectedItem is not ComboBoxItem selectedRole ||
                !int.TryParse(selectedRole.Tag?.ToString(), out int roleId))
            {
                MessageBox.Show("Выберите роль пользователя.");
                return;
            }

            string fullName = FullNameTextBox.Text.Trim();
            string phone = PhoneTextBox.Text.Trim();
            string email = EmailTextBox.Text.Trim();

            // Проверка данных клиента
            if (roleId == 1)
            {
                if (string.IsNullOrWhiteSpace(fullName) ||
                    string.IsNullOrWhiteSpace(phone) ||
                    string.IsNullOrWhiteSpace(email))
                {
                    MessageBox.Show(
                        "Заполните ФИО, телефон и Email клиента.");
                    return;
                }

                if (fullName.Length > 200 ||
                    phone.Length > 30 ||
                    email.Length > 100)
                {
                    MessageBox.Show(
                        "Проверьте длину введённых данных клиента.");
                    return;
                }
            }

            string passwordHash =
                PasswordHasher.HashPassword(password);

            try
            {
                CreateUserButton.IsEnabled = false;

                await using var connection =
                    Database.CreateConnection();

                await connection.OpenAsync();

                await using var transaction =
                    await connection.BeginTransactionAsync(
                        IsolationLevel.ReadCommitted);

                try
                {
                    int? clientId = null;

                    // Для клиента сначала создаём запись в таблице Клиенты
                    if (roleId == 1)
                    {
                        const string clientSql = @"
                            INSERT INTO dbo.Клиенты
                            (
                                ФИО,
                                Телефон,
                                Email
                            )
                            OUTPUT INSERTED.IDКлиента
                            VALUES
                            (
                                @FullName,
                                @Phone,
                                @Email
                            );";

                        await using var clientCommand =
                            new SqlCommand(
                                clientSql,
                                connection,
                                (SqlTransaction)transaction);

                        clientCommand.Parameters.Add(
                            "@FullName",
                            SqlDbType.NVarChar,
                            200).Value = fullName;

                        clientCommand.Parameters.Add(
                            "@Phone",
                            SqlDbType.NVarChar,
                            30).Value = phone;

                        clientCommand.Parameters.Add(
                            "@Email",
                            SqlDbType.NVarChar,
                            100).Value = email;

                        clientId = Convert.ToInt32(
                            await clientCommand.ExecuteScalarAsync());
                    }

                    // Создаём учётную запись пользователя
                    const string userSql = @"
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
                            @RoleId,
                            @ClientId,
                            1,
                            SYSDATETIME()
                        );";

                    await using var userCommand =
                        new SqlCommand(
                            userSql,
                            connection,
                            (SqlTransaction)transaction);

                    userCommand.Parameters.Add(
                        "@Login",
                        SqlDbType.NVarChar,
                        50).Value = login;

                    userCommand.Parameters.Add(
                        "@Hash",
                        SqlDbType.NVarChar,
                        255).Value = passwordHash;

                    userCommand.Parameters.Add(
                        "@RoleId",
                        SqlDbType.Int).Value = roleId;

                    userCommand.Parameters.Add(
                        "@ClientId",
                        SqlDbType.Int).Value =
                            clientId.HasValue
                                ? clientId.Value
                                : DBNull.Value;

                    await userCommand.ExecuteNonQueryAsync();

                    await transaction.CommitAsync();

                    MessageBox.Show(
                        $"Пользователь {login} успешно создан!",
                        "Регистрация завершена",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    LoginTextBox.Clear();
                    PasswordInput.Clear();
                    FullNameTextBox.Clear();
                    PhoneTextBox.Clear();
                    EmailTextBox.Clear();
                    RoleComboBox.SelectedIndex = 0;
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
            {
                MessageBox.Show(
                    "Пользователь с таким логином уже существует.",
                    "Ошибка регистрации",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось создать пользователя:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                CreateUserButton.IsEnabled = true;
            }
        }

        // Закрытие окна
        private void CloseButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            Close();
        }
    }
}
