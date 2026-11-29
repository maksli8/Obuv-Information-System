
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ObuvCompanyApp.Data;
using ObuvCompanyApp.Models;

namespace ObuvCompanyApp
{
    public partial class OrdersWindow : Window
    {
        private readonly OrderRepository _repository = new();
        private readonly bool _isAdmin;

        public OrdersWindow(string? role)
        {
            InitializeComponent();

            _isAdmin = role == "Администратор";

            AddOrderButton.Visibility = _isAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            EditOrderButton.Visibility = _isAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            DeleteOrderButton.Visibility = _isAdmin
                ? Visibility.Visible
                : Visibility.Collapsed;

            EditOrderButton.IsEnabled = false;
            DeleteOrderButton.IsEnabled = false;

            Loaded += OrdersWindow_Loaded;
        }

        // Загрузка окна
        private async void OrdersWindow_Loaded(
            object sender,
            RoutedEventArgs e)
        {
            await LoadOrdersAsync();
        }

        // Загрузка списка заказов
        private async Task LoadOrdersAsync()
        {
            try
            {
                OrdersDataGrid.ItemsSource =
                    await _repository.GetOrdersAsync();

                OrderItemsDataGrid.ItemsSource = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить заказы:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Просмотр состава выбранного заказа
        private void OrdersDataGrid_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (OrdersDataGrid.SelectedItem is Order selectedOrder)
            {
                OrderItemsDataGrid.ItemsSource = selectedOrder.Items;

                EditOrderButton.IsEnabled = _isAdmin;
                DeleteOrderButton.IsEnabled = _isAdmin;
            }
            else
            {
                OrderItemsDataGrid.ItemsSource = null;

                EditOrderButton.IsEnabled = false;
                DeleteOrderButton.IsEnabled = false;
            }
        }

        // Создание заказа
        private async void AddOrderButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (!_isAdmin)
                return;

            var addWindow = new AddOrderWindow
            {
                Owner = this
            };

            if (addWindow.ShowDialog() == true)
            {
                await LoadOrdersAsync();
            }
        }

        // Редактирование заказа
        private async void EditOrderButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (!_isAdmin)
                return;

            if (OrdersDataGrid.SelectedItem is not Order selectedOrder)
            {
                MessageBox.Show(
                    "Сначала выберите заказ для редактирования.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var editWindow = new AddOrderWindow(selectedOrder)
            {
                Owner = this
            };

            if (editWindow.ShowDialog() == true)
            {
                await LoadOrdersAsync();
            }
        }

        // Удаление заказа
        private async void DeleteOrderButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (!_isAdmin)
                return;

            if (OrdersDataGrid.SelectedItem is not Order selectedOrder)
            {
                MessageBox.Show(
                    "Сначала выберите заказ.",
                    "Внимание",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var result = MessageBox.Show(
                $"Вы действительно хотите удалить заказ №{selectedOrder.OrderId}?\n" +
                "Товары из заказа будут возвращены на склад.",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                bool deleted = await _repository.DeleteOrderAsync(
                    selectedOrder.OrderId);

                if (deleted)
                {
                    MessageBox.Show(
                        "Заказ успешно удалён.\nОстатки товаров восстановлены.",
                        "Успешно",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    await LoadOrdersAsync();
                }
                else
                {
                    MessageBox.Show(
                        "Заказ не найден или не был удалён.",
                        "Внимание",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось удалить заказ:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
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
