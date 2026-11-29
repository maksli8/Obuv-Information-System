
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using ObuvCompanyApp.Data;
using ObuvCompanyApp.Models;

namespace ObuvCompanyApp
{
    public partial class CatalogWindow : Window
    {
        private readonly ProductRepository _repository = new();
        private readonly AuthenticatedUser? _currentUser;

        private List<Product> _allProducts = new();
        private ICollectionView? _productsView;

        private readonly DispatcherTimer _refreshTimer;

        public CatalogWindow(AuthenticatedUser? user)
        {
            InitializeComponent();

            _currentUser = user;

            string role = _currentUser?.Role ?? "Гость";

            bool canSearch =
                role == "Администратор" ||
                role == "Менеджер";

            OrdersButton.Visibility =
                canSearch ? Visibility.Visible : Visibility.Collapsed;

            ProductsButton.Visibility =
                role == "Администратор"
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            UsersButton.Visibility =
                role == "Администратор"
                    ? Visibility.Visible
                    : Visibility.Collapsed;

            SearchPanel.Visibility =
                canSearch ? Visibility.Visible : Visibility.Collapsed;

            // Автоматическое обновление каждые 10 секунд
            _refreshTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(10)
            };

            _refreshTimer.Tick += RefreshTimer_Tick;

            Loaded += CatalogWindow_Loaded;
            Closed += CatalogWindow_Closed;
        }

        // Первоначальная загрузка
        private async void CatalogWindow_Loaded(
            object sender, RoutedEventArgs e)
        {
            Title = $"ООО «Обувь» — Каталог товаров ({_currentUser?.Role ?? "Гость"})";

            await RefreshProductsAsync();

            _refreshTimer.Start();
        }

        // Автоматическое обновление
        private async void RefreshTimer_Tick(
            object? sender, EventArgs e)
        {
            await RefreshProductsAsync();
        }

        // Остановка таймера при закрытии окна
        private void CatalogWindow_Closed(
            object? sender, EventArgs e)
        {
            _refreshTimer.Stop();
        }

        // Загрузка товаров из базы
        private async System.Threading.Tasks.Task RefreshProductsAsync()
        {
            try
            {
                int? selectedCategoryIndex = CategoryComboBox.SelectedIndex;
                int selectedSortIndex = SortComboBox.SelectedIndex;

                _allProducts = await _repository.GetProductsAsync();

                // Обновляем категории
                var categories = _allProducts
                    .Select(p => p.Category)
                    .Where(c => !string.IsNullOrWhiteSpace(c))
                    .Distinct()
                    .OrderBy(c => c)
                    .ToList();

                categories.Insert(0, "Все категории");

                CategoryComboBox.ItemsSource = categories;

                if (selectedCategoryIndex.HasValue &&
                    selectedCategoryIndex.Value >= 0 &&
                    selectedCategoryIndex.Value < categories.Count)
                {
                    CategoryComboBox.SelectedIndex =
                        selectedCategoryIndex.Value;
                }
                else
                {
                    CategoryComboBox.SelectedIndex = 0;
                }

                if (selectedSortIndex >= 0 &&
                    selectedSortIndex < SortComboBox.Items.Count)
                {
                    SortComboBox.SelectedIndex = selectedSortIndex;
                }
                else
                {
                    SortComboBox.SelectedIndex = 0;
                }

                // Создаём представление списка
                _productsView =
                    CollectionViewSource.GetDefaultView(_allProducts);

                _productsView.Filter = FilterProduct;

                ProductsItemsControl.ItemsSource = _productsView;

                ApplySorting();

                _productsView.Refresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось обновить каталог:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Поиск и фильтрация
        private bool FilterProduct(object item)
        {
            if (item is not Product product)
                return false;

            string search = SearchTextBox.Text.Trim();

            bool matchesSearch =
                string.IsNullOrWhiteSpace(search) ||
                product.Article.Contains(
                    search, StringComparison.OrdinalIgnoreCase) ||
                product.Name.Contains(
                    search, StringComparison.OrdinalIgnoreCase);

            string? selectedCategory =
                CategoryComboBox.SelectedItem as string;

            bool matchesCategory =
                string.IsNullOrWhiteSpace(selectedCategory) ||
                selectedCategory == "Все категории" ||
                product.Category == selectedCategory;

            return matchesSearch && matchesCategory;
        }

        // Поиск по тексту
        private void SearchTextBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            _productsView?.Refresh();
        }

        // Фильтр по категории
        private void CategoryComboBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            _productsView?.Refresh();
        }

        // Сортировка
        private void SortComboBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            ApplySorting();
        }

        private void ApplySorting()
        {
            if (_productsView == null)
                return;

            _productsView.SortDescriptions.Clear();

            if (SortComboBox.SelectedIndex == 1)
            {
                _productsView.SortDescriptions.Add(
                    new SortDescription(
                        nameof(Product.Price),
                        ListSortDirection.Ascending));
            }
            else if (SortComboBox.SelectedIndex == 2)
            {
                _productsView.SortDescriptions.Add(
                    new SortDescription(
                        nameof(Product.Price),
                        ListSortDirection.Descending));
            }

            _productsView.Refresh();
        }

        // Очистка фильтров
        private void ClearSearchButton_Click(
            object sender, RoutedEventArgs e)
        {
            SearchTextBox.Clear();
            CategoryComboBox.SelectedIndex = 0;
            SortComboBox.SelectedIndex = 0;

            _productsView?.Refresh();
        }

        // Открытие заказов
        private void OrdersButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (_currentUser?.Role != "Администратор" &&
                _currentUser?.Role != "Менеджер")
                return;

            var ordersWindow = new OrdersWindow(_currentUser.Role)
            {
                Owner = this
            };

            ordersWindow.ShowDialog();
        }

        // Управление товарами
        private async void ProductsButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (_currentUser?.Role != "Администратор")
                return;

            _refreshTimer.Stop();

            var productsWindow = new ProductManagementWindow
            {
                Owner = this
            };

            productsWindow.ShowDialog();

            await RefreshProductsAsync();

            _refreshTimer.Start();
        }

        // Управление пользователями
        private void UsersButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (_currentUser?.Role != "Администратор")
                return;

            var usersWindow = new UsersWindow
            {
                Owner = this
            };

            usersWindow.ShowDialog();
        }
    }
}
