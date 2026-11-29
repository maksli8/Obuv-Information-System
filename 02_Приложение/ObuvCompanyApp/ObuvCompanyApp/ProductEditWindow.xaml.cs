
using Microsoft.Data.SqlClient;
using Microsoft.Win32;
using ObuvCompanyApp.Data;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

namespace ObuvCompanyApp
{
    public partial class ProductEditWindow : Window
    {
        private readonly string? _article;
        private byte[]? _photoBytes;

        private readonly Dictionary<int, System.Windows.Controls.TextBox> _sizeFields;

        public ProductEditWindow(string? article = null)
        {
            InitializeComponent();

            _article = article;

            _sizeFields = new Dictionary<int, System.Windows.Controls.TextBox>
            {
                { 36, Size36TextBox },
                { 37, Size37TextBox },
                { 38, Size38TextBox },
                { 39, Size39TextBox },
                { 40, Size40TextBox },
                { 41, Size41TextBox },
                { 42, Size42TextBox },
                { 43, Size43TextBox },
                { 44, Size44TextBox },
                { 45, Size45TextBox },
                { 46, Size46TextBox }
            };

            Loaded += ProductEditWindow_Loaded;
        }

        private async void ProductEditWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(_article))
            {
                WindowTitleText.Text = "Редактирование товара";
                ArticleTextBox.IsReadOnly = true;

                await LoadProductAsync();
            }
            else
            {
                WindowTitleText.Text = "Добавление товара";
            }
        }

        private async Task LoadProductAsync()
        {
            try
            {
                await using var connection = Database.CreateConnection();
                await connection.OpenAsync();

                const string productSql = @"
                    SELECT Артикул, Наименование, ЕдиницаИзмерения,
                           Цена, Поставщик, Производитель, Категория,
                           Скидка, Описание, Фото, Состав
                    FROM dbo.Товары
                    WHERE Артикул = @Article;";

                await using (var command = new SqlCommand(productSql, connection))
                {
                    command.Parameters.AddWithValue("@Article", _article!);

                    await using var reader = await command.ExecuteReaderAsync();

                    if (!await reader.ReadAsync())
                    {
                        MessageBox.Show("Товар не найден.");
                        Close();
                        return;
                    }

                    ArticleTextBox.Text = reader.GetString(0);
                    NameTextBox.Text = reader.GetString(1);
                    UnitTextBox.Text = reader.IsDBNull(2) ? "пара" : reader.GetString(2);
                    PriceTextBox.Text = reader.GetDecimal(3).ToString(CultureInfo.CurrentCulture);
                    SupplierTextBox.Text = reader.IsDBNull(4) ? "" : reader.GetString(4);
                    ManufacturerTextBox.Text = reader.IsDBNull(5) ? "" : reader.GetString(5);
                    CategoryTextBox.Text = reader.IsDBNull(6) ? "" : reader.GetString(6);
                    DiscountTextBox.Text = reader.GetInt32(7).ToString();
                    DescriptionTextBox.Text = reader.IsDBNull(8) ? "" : reader.GetString(8);
                    CompositionTextBox.Text = reader.IsDBNull(10) ? "" : reader.GetString(10);

                    if (!reader.IsDBNull(9))
                    {
                        _photoBytes = (byte[])reader.GetValue(9);
                        PhotoPathTextBox.Text = "Фотография загружена";
                    }
                }

                const string stockSql = @"
                    SELECT r.IDРазмер, s.Размер, r.Количество
                    FROM dbo.Остатки r
                    INNER JOIN dbo.Размеры s ON s.IDРазмер = r.IDРазмер
                    WHERE r.Артикул = @Article;";

                await using var stockCommand = new SqlCommand(stockSql, connection);
                stockCommand.Parameters.AddWithValue("@Article", _article!);

                await using var stockReader = await stockCommand.ExecuteReaderAsync();

                while (await stockReader.ReadAsync())
                {
                    int size = Convert.ToInt32(stockReader.GetValue(1));

                    if (_sizeFields.TryGetValue(size, out var textBox))
                    {
                        textBox.Text = stockReader.GetInt32(2).ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка загрузки товара:\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void SelectPhotoButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите фотографию товара",
                Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    _photoBytes = File.ReadAllBytes(dialog.FileName);
                    PhotoPathTextBox.Text = Path.GetFileName(dialog.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Не удалось загрузить фотографию:\n{ex.Message}");
                }
            }
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateFields(out decimal price, out int discount,
                    out Dictionary<int, int> stocks))
            {
                return;
            }

            try
            {
                await using var connection = Database.CreateConnection();
                await connection.OpenAsync();

                await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

                try
                {
                    int totalQuantity = 0;

                    foreach (var quantity in stocks.Values)
                        totalQuantity += quantity;

                    const string productSql = @"
                        IF EXISTS (SELECT 1 FROM dbo.Товары WHERE Артикул = @Article)
                        BEGIN
                            UPDATE dbo.Товары
                            SET Наименование = @Name,
                                ЕдиницаИзмерения = @Unit,
                                Цена = @Price,
                                Поставщик = @Supplier,
                                Производитель = @Manufacturer,
                                Категория = @Category,
                                Скидка = @Discount,
                                КоличествоНаСкладе = @TotalQuantity,
                                Описание = @Description,
                                Фото = @Photo,
                                Состав = @Composition
                            WHERE Артикул = @Article;
                        END
                        ELSE
                        BEGIN
                            INSERT INTO dbo.Товары
                            (Артикул, Наименование, ЕдиницаИзмерения, Цена,
                             Поставщик, Производитель, Категория, Скидка,
                             КоличествоНаСкладе, Описание, Фото, Состав)
                            VALUES
                            (@Article, @Name, @Unit, @Price,
                             @Supplier, @Manufacturer, @Category, @Discount,
                             @TotalQuantity, @Description, @Photo, @Composition);
                        END;";

                    await using (var command = new SqlCommand(productSql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@Article", ArticleTextBox.Text.Trim());
                        command.Parameters.AddWithValue("@Name", NameTextBox.Text.Trim());
                        command.Parameters.AddWithValue("@Unit", UnitTextBox.Text.Trim());
                        command.Parameters.AddWithValue("@Price", price);
                        command.Parameters.AddWithValue("@Supplier", SupplierTextBox.Text.Trim());
                        command.Parameters.AddWithValue("@Manufacturer", ManufacturerTextBox.Text.Trim());
                        command.Parameters.AddWithValue("@Category", CategoryTextBox.Text.Trim());
                        command.Parameters.AddWithValue("@Discount", discount);
                        command.Parameters.AddWithValue("@TotalQuantity", totalQuantity);
                        command.Parameters.AddWithValue("@Description",
                            string.IsNullOrWhiteSpace(DescriptionTextBox.Text)
                                ? DBNull.Value
                                : DescriptionTextBox.Text.Trim());
                        command.Parameters.AddWithValue("@Photo",
                            _photoBytes == null ? DBNull.Value : _photoBytes);
                        command.Parameters.AddWithValue("@Composition", CompositionTextBox.Text.Trim());

                        await command.ExecuteNonQueryAsync();
                    }

                    foreach (var item in stocks)
                    {
                        const string stockSql = @"
                            DECLARE @SizeId int;

                            SELECT @SizeId = IDРазмер
                            FROM dbo.Размеры
                            WHERE Размер = @Size;

                            IF @SizeId IS NULL
                                THROW 50001, N'Не найден размер обуви.', 1;

                            IF EXISTS (
                                SELECT 1 FROM dbo.Остатки
                                WHERE Артикул = @Article AND IDРазмер = @SizeId
                            )
                            BEGIN
                                UPDATE dbo.Остатки
                                SET Количество = @Quantity
                                WHERE Артикул = @Article AND IDРазмер = @SizeId;
                            END
                            ELSE
                            BEGIN
                                INSERT INTO dbo.Остатки (Артикул, IDРазмер, Количество)
                                VALUES (@Article, @SizeId, @Quantity);
                            END;";

                        await using var stockCommand =
                            new SqlCommand(stockSql, connection, transaction);

                        stockCommand.Parameters.AddWithValue("@Article", ArticleTextBox.Text.Trim());
                        stockCommand.Parameters.AddWithValue("@Size", item.Key);
                        stockCommand.Parameters.AddWithValue("@Quantity", item.Value);

                        await stockCommand.ExecuteNonQueryAsync();
                    }

                    await transaction.CommitAsync();

                    MessageBox.Show(
                        "Товар успешно сохранён!",
                        "Готово",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    DialogResult = true;
                    Close();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось сохранить товар:\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private bool ValidateFields(
            out decimal price,
            out int discount,
            out Dictionary<int, int> stocks)
        {
            price = 0;
            discount = 0;
            stocks = new Dictionary<int, int>();

            if (string.IsNullOrWhiteSpace(ArticleTextBox.Text) ||
                string.IsNullOrWhiteSpace(NameTextBox.Text) ||
                string.IsNullOrWhiteSpace(CategoryTextBox.Text) ||
                string.IsNullOrWhiteSpace(ManufacturerTextBox.Text) ||
                string.IsNullOrWhiteSpace(CompositionTextBox.Text) ||
                string.IsNullOrWhiteSpace(UnitTextBox.Text))
            {
                MessageBox.Show("Заполните все обязательные поля товара.");
                return false;
            }

            if (!decimal.TryParse(
                    PriceTextBox.Text.Trim().Replace(',', '.'),
                    NumberStyles.Any,
                    CultureInfo.InvariantCulture,
                    out price) || price <= 0)
            {
                MessageBox.Show("Введите корректную цену больше нуля.");
                return false;
            }

            if (!int.TryParse(DiscountTextBox.Text, out discount) ||
                discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть числом от 0 до 100.");
                return false;
            }

            foreach (var item in _sizeFields)
            {
                if (!int.TryParse(item.Value.Text, out int quantity) || quantity < 0)
                {
                    MessageBox.Show($"Проверьте остаток для размера {item.Key}.");
                    return false;
                }

                stocks[item.Key] = quantity;
            }

            return true;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
