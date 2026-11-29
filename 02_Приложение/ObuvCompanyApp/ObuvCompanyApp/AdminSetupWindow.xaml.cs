
using System;
using System.Windows;
using ObuvCompanyApp.Data;

namespace ObuvCompanyApp
{
    public partial class AdminSetupWindow : Window
    {
        private readonly AuthRepository _authRepository = new();

        public AdminSetupWindow()
        {
            InitializeComponent();
        }

        // Создание администратора
        private async void CreateAdminButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            string login = SetupLoginTextBox.Text.Trim();
            string password = SetupPasswordBox.Password;
            string confirmPassword = ConfirmPasswordBox.Password;

            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                MessageBox.Show(
                    "Заполните все поля.",
                    "Проверка данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (password != confirmPassword)
            {
                MessageBox.Show(
                    "Пароли не совпадают.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                CreateAdminButton.IsEnabled = false;

                bool created = await _authRepository.CreateInitialAdminAsync(
                    login,
                    password);

                if (!created)
                {
                    MessageBox.Show(
                        "Первоначальная регистрация уже недоступна. " +
                        "В базе уже существует пользователь.",
                        "Регистрация",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                MessageBox.Show(
                    "Администратор успешно создан!",
                    "Регистрация завершена",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось создать администратора:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                if (IsVisible)
                    CreateAdminButton.IsEnabled = true;
            }
        }

        // Закрытие окна
        private void CancelButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            Close();
        }
    }
}
