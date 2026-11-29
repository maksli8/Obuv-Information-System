
using Microsoft.Data.SqlClient;
using ObuvCompanyApp.Data;
using ObuvCompanyApp.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ObuvCompanyApp
{
    public partial class AddOrderWindow : Window
    {
        private decimal _price;

        private readonly ObservableCollection<CartItem> _cart = new();
        private readonly Order? _editingOrder;

        public AddOrderWindow()
            : this(null)
        {
        }

        // Конструктор для создания и редактирования заказа
        public AddOrderWindow(Order? order)
        {
            InitializeComponent();

            _editingOrder = order;

            CartDataGrid.ItemsSource = _cart;

            if (_editingOrder != null)
            {
                Title = "Редактирование заказа";
                SaveButton.Content = "Сохранить изменения";
            }

            Loaded += AddOrderWindow_Loaded;
        }

        private async void AddOrderWindow_Loaded(
            object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadClientsAsync();
                await LoadProductsAsync();

                if (_editingOrder != null)
                {
                    ClientComboBox.SelectedValue = _editingOrder.ClientId;
                    await LoadExistingItemsAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки данных:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Загрузка клиентов
        private async Task LoadClientsAsync()
        {
            var clients = new List<ClientItem>();

            const string sql = @"
                SELECT IDКлиента, ФИО
                FROM dbo.Клиенты
                ORDER BY ФИО;";

            await using var connection = Database.CreateConnection();
            await connection.OpenAsync();

            await using var command = new SqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                clients.Add(new ClientItem
                {
                    ClientId = reader.GetInt32(0),
                    FullName = reader.GetString(1)
                });
            }

            ClientComboBox.ItemsSource = clients;

            if (_editingOrder == null && clients.Count > 0)
                ClientComboBox.SelectedIndex = 0;
        }

        // Загрузка товаров
        private async Task LoadProductsAsync()
        {
            var products = new List<ProductItem>();

            const string sql = @"
                SELECT Артикул, Наименование, Цена
                FROM dbo.Товары
                ORDER BY Наименование;";

            await using var connection = Database.CreateConnection();
            await connection.OpenAsync();

            await using var command = new SqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                products.Add(new ProductItem
                {
                    Article = reader.GetString(0),
                    Name = reader.GetString(1),
                    Price = reader.GetDecimal(2)
                });
            }

            ProductComboBox.ItemsSource = products;

            if (products.Count > 0)
                ProductComboBox.SelectedIndex = 0;
        }

        // Загрузка размеров выбранного товара
        private async void ProductComboBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            SizeComboBox.ItemsSource = null;
            _price = 0;
            PriceTextBox.Text = "";

            if (ProductComboBox.SelectedItem is not ProductItem product)
                return;

            try
            {
                _price = product.Price;
                PriceTextBox.Text = _price.ToString("N2") + " руб.";

                var sizes = new List<SizeItem>();

                const string sql = @"
                    SELECT
                        r.IDРазмер,
                        r.Размер,
                        o.Количество +
                        ISNULL(
                            (
                                SELECT SUM(s.Количество)
                                FROM dbo.СоставЗаказа s
                                WHERE s.IDЗаказа = @OrderId
                                  AND s.Артикул = o.Артикул
                                  AND s.IDРазмер = o.IDРазмер
                            ), 0
                        ) AS ДоступноеКоличество
                    FROM dbo.Остатки o
                    INNER JOIN dbo.Размеры r
                        ON o.IDРазмер = r.IDРазмер
                    WHERE o.Артикул = @Article
                      AND (
                        o.Количество +
                        ISNULL(
                            (
                                SELECT SUM(s.Количество)
                                FROM dbo.СоставЗаказа s
                                WHERE s.IDЗаказа = @OrderId
                                  AND s.Артикул = o.Артикул
                                  AND s.IDРазмер = o.IDРазмер
                            ), 0
                        )
                      ) > 0
                    ORDER BY r.Размер;";

                await using var connection = Database.CreateConnection();
                await connection.OpenAsync();

                await using var command = new SqlCommand(sql, connection);

                command.Parameters.AddWithValue(
                    "@Article", product.Article);

                command.Parameters.AddWithValue(
                    "@OrderId",
                    _editingOrder == null
                        ? DBNull.Value
                        : _editingOrder.OrderId);

                await using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    sizes.Add(new SizeItem
                    {
                        SizeId = reader.GetInt32(0),
                        Size = reader.GetDecimal(1),
                        Quantity = reader.GetInt32(2)
                    });
                }

                SizeComboBox.ItemsSource = sizes;

                if (sizes.Count > 0)
                    SizeComboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ошибка загрузки размеров:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Загрузка существующих позиций заказа
        private async Task LoadExistingItemsAsync()
        {
            if (_editingOrder == null)
                return;

            const string sql = @"
                SELECT
                    s.Артикул,
                    t.Наименование,
                    s.IDРазмер,
                    r.Размер,
                    s.Количество,
                    s.ЦенаНаМоментЗаказа,
                    o.Количество + s.Количество
                FROM dbo.СоставЗаказа s
                INNER JOIN dbo.Товары t
                    ON s.Артикул = t.Артикул
                INNER JOIN dbo.Размеры r
                    ON s.IDРазмер = r.IDРазмер
                INNER JOIN dbo.Остатки o
                    ON s.Артикул = o.Артикул
                   AND s.IDРазмер = o.IDРазмер
                WHERE s.IDЗаказа = @OrderId;";

            await using var connection = Database.CreateConnection();
            await connection.OpenAsync();

            await using var command = new SqlCommand(sql, connection);

            command.Parameters.AddWithValue(
                "@OrderId", _editingOrder.OrderId);

            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                _cart.Add(new CartItem
                {
                    Article = reader.GetString(0),
                    ProductName = reader.GetString(1),
                    SizeId = reader.GetInt32(2),
                    Size = reader.GetDecimal(3),
                    Quantity = reader.GetInt32(4),
                    Price = reader.GetDecimal(5),
                    AvailableQuantity = reader.GetInt32(6)
                });
            }

            CartDataGrid.Items.Refresh();
            UpdateTotal();
        }

        // Добавление позиции в корзину
        private void AddItemButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (ProductComboBox.SelectedItem is not ProductItem product)
            {
                MessageBox.Show("Выберите модель обуви.");
                return;
            }

            if (SizeComboBox.SelectedItem is not SizeItem size)
            {
                MessageBox.Show("Выберите доступный размер.");
                return;
            }

            if (!int.TryParse(QuantityTextBox.Text, out int quantity)
                || quantity <= 0)
            {
                MessageBox.Show("Введите корректное количество.");
                return;
            }

            var existingItem = _cart.FirstOrDefault(x =>
                x.Article == product.Article &&
                x.SizeId == size.SizeId);

            int alreadyAdded = existingItem?.Quantity ?? 0;

            if (alreadyAdded + quantity > size.Quantity)
            {
                MessageBox.Show(
                    $"Доступно {size.Quantity} пар.\n" +
                    $"Уже добавлено в заказ: {alreadyAdded}.\n" +
                    $"Можно добавить ещё: {size.Quantity - alreadyAdded}.");
                return;
            }

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                _cart.Add(new CartItem
                {
                    Article = product.Article,
                    ProductName = product.Name,
                    SizeId = size.SizeId,
                    Size = size.Size,
                    Quantity = quantity,
                    Price = product.Price,
                    AvailableQuantity = size.Quantity
                });
            }

            CartDataGrid.Items.Refresh();
            UpdateTotal();

            QuantityTextBox.Text = "1";

            MessageBox.Show(
                "Товар добавлен в заказ.",
                "Корзина",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        // Удаление позиции из корзины
        private void RemoveItemButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (CartDataGrid.SelectedItem is not CartItem selectedItem)
            {
                MessageBox.Show("Выберите позицию для удаления.");
                return;
            }

            _cart.Remove(selectedItem);
            UpdateTotal();
        }

        // Пересчёт общей суммы
        private void UpdateTotal()
        {
            decimal total = _cart.Sum(x => x.LineTotal);
            TotalTextBlock.Text = total.ToString("N2") + " руб.";
        }

        // Сохранение заказа
        private async void SaveButton_Click(
            object sender, RoutedEventArgs e)
        {
            if (ClientComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите клиента.");
                return;
            }

            if (_cart.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы одну позицию в заказ.");
                return;
            }

            int clientId = (int)ClientComboBox.SelectedValue;

            SaveButton.IsEnabled = false;

            try
            {
                if (_editingOrder != null)
                {
                    // Сохранение изменений существующего заказа
                    var items = _cart.Select(item => new OrderEditItem
                    {
                        Article = item.Article,
                        SizeId = item.SizeId,
                        Quantity = item.Quantity,
                        Price = item.Price
                    }).ToList();

                    await new OrderRepository().UpdateOrderAsync(
                        _editingOrder.OrderId,
                        clientId,
                        items);

                    decimal total = _cart.Sum(x => x.LineTotal);

                    MessageBox.Show(
                        $"Заказ №{_editingOrder.OrderId} успешно изменён!\n" +
                        $"Количество позиций: {_cart.Count}\n" +
                        $"Общая сумма: {total:N2} руб.",
                        "Изменения сохранены",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                else
                {
                    // Создание нового заказа
                    await CreateNewOrderAsync(clientId);
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось сохранить заказ:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                SaveButton.IsEnabled = true;
            }
        }

        // Создание нового заказа
        private async Task CreateNewOrderAsync(int clientId)
        {
            const string updateStockSql = @"
                UPDATE dbo.Остатки
                SET Количество = Количество - @Quantity
                WHERE Артикул = @Article
                  AND IDРазмер = @SizeId
                  AND Количество >= @Quantity;";

            const string insertOrderSql = @"
                INSERT INTO dbo.Заказы (IDКлиента, ДатаЗаказа)
                OUTPUT INSERTED.IDЗаказа
                VALUES (@ClientId, SYSDATETIME());";

            const string insertItemSql = @"
                INSERT INTO dbo.СоставЗаказа
                    (IDЗаказа, Артикул, IDРазмер,
                     Количество, ЦенаНаМоментЗаказа)
                VALUES
                    (@OrderId, @Article, @SizeId,
                     @Quantity, @Price);";

            await using var connection = Database.CreateConnection();
            await connection.OpenAsync();

            await using var transaction =
                (SqlTransaction)await connection.BeginTransactionAsync();

            try
            {
                // Списываем товары со склада
                foreach (var item in _cart)
                {
                    await using var stockCommand = new SqlCommand(
                        updateStockSql, connection, transaction);

                    stockCommand.Parameters.AddWithValue(
                        "@Quantity", item.Quantity);

                    stockCommand.Parameters.AddWithValue(
                        "@Article", item.Article);

                    stockCommand.Parameters.AddWithValue(
                        "@SizeId", item.SizeId);

                    int affected = await stockCommand.ExecuteNonQueryAsync();

                    if (affected == 0)
                    {
                        throw new InvalidOperationException(
                            $"Недостаточно товара на складе: " +
                            $"{item.ProductName}, размер {item.Size}.");
                    }
                }

                // Создаём заказ
                int orderId;

                await using (var orderCommand = new SqlCommand(
                    insertOrderSql, connection, transaction))
                {
                    orderCommand.Parameters.AddWithValue(
                        "@ClientId", clientId);

                    orderId = Convert.ToInt32(
                        await orderCommand.ExecuteScalarAsync());
                }

                // Сохраняем позиции
                foreach (var item in _cart)
                {
                    await using var itemCommand = new SqlCommand(
                        insertItemSql, connection, transaction);

                    itemCommand.Parameters.AddWithValue(
                        "@OrderId", orderId);

                    itemCommand.Parameters.AddWithValue(
                        "@Article", item.Article);

                    itemCommand.Parameters.AddWithValue(
                        "@SizeId", item.SizeId);

                    itemCommand.Parameters.AddWithValue(
                        "@Quantity", item.Quantity);

                    itemCommand.Parameters.AddWithValue(
                        "@Price", item.Price);

                    await itemCommand.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();

                decimal total = _cart.Sum(x => x.LineTotal);

                MessageBox.Show(
                    $"Заказ №{orderId} успешно создан!\n" +
                    $"Количество позиций: {_cart.Count}\n" +
                    $"Общая сумма: {total:N2} руб.",
                    "Заказ сохранён",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private void CancelButton_Click(
            object sender, RoutedEventArgs e)
        {
            Close();
        }

        // Модели данных
        public class ClientItem
        {
            public int ClientId { get; set; }
            public string FullName { get; set; } = "";
        }

        public class ProductItem
        {
            public string Article { get; set; } = "";
            public string Name { get; set; } = "";
            public decimal Price { get; set; }
        }

        public class SizeItem
        {
            public int SizeId { get; set; }
            public decimal Size { get; set; }
            public int Quantity { get; set; }
        }

        public class CartItem : INotifyPropertyChanged
        {
            private int _quantity;

            public string Article { get; set; } = "";
            public string ProductName { get; set; } = "";
            public int SizeId { get; set; }
            public decimal Size { get; set; }
            public int AvailableQuantity { get; set; }
            public decimal Price { get; set; }

            public int Quantity
            {
                get => _quantity;
                set
                {
                    _quantity = value;
                    OnPropertyChanged(nameof(Quantity));
                    OnPropertyChanged(nameof(LineTotal));
                }
            }

            public decimal LineTotal => Quantity * Price;

            public event PropertyChangedEventHandler? PropertyChanged;

            private void OnPropertyChanged(string propertyName)
            {
                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}
