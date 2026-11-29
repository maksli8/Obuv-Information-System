
using System;
using System.Windows;
using ObuvCompanyApp.Data;

namespace ObuvCompanyApp
{
    public partial class MainWindow : Window
    {
        private readonly AuthRepository _authRepository = new();

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            try
            {
                bool hasUsers = await _authRepository.HasAnyUsersAsync();

                if (!hasUsers)
                {
                    var setupWindow = new AdminSetupWindow
                    {
                        Owner = this
                    };

                    bool? result = setupWindow.ShowDialog();

                    if (result != true)
                        Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось проверить пользователей:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Close();
            }
        }

        private async void LoginButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordInput.Password;

            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите логин и пароль.");
                return;
            }

            try
            {
                var user = await _authRepository.AuthenticateAsync(
                    login, password);

                if (user == null)
                {
                    MessageBox.Show("Неверный логин или пароль.");
                    return;
                }

                OpenCatalog(user);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка авторизации:\n" + ex.Message);
            }
        }

        private void GuestButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            OpenCatalog(null);
        }

        private void OpenCatalog(AuthenticatedUser? user)
        {
            var catalog = new CatalogWindow(user);

            catalog.Owner = this;
            catalog.Closed += (s, e) => Show();

            Hide();
            catalog.Show();
        }
    }
}
