
using ObuvCompanyApp.Data;
using ObuvCompanyApp.Models;
using Microsoft.Data.SqlClient;
using System;
using System.Windows;

namespace ObuvCompanyApp
{
    public partial class ProductManagementWindow : Window
    {
        private readonly ProductRepository _repository = new();

        public ProductManagementWindow()
        {
            InitializeComponent();
            Loaded += ProductManagementWindow_Loaded;
        }

        private async void ProductManagementWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadProductsAsync();
        }

        private async System.Threading.Tasks.Task LoadProductsAsync()
        {
            try
            {
                ProductsDataGrid.ItemsSource = await _repository.GetProductsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось загрузить товары:\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new ProductEditWindow
            {
                Owner = this
            };

            if (window.ShowDialog() == true)
            {
                await LoadProductsAsync();
            }
        }

        private async void EditProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsDataGrid.SelectedItem is not Product selectedProduct)
            {
                MessageBox.Show("Выберите товар для редактирования.");
                return;
            }

            var window = new ProductEditWindow(selectedProduct.Article)
            {
                Owner = this
            };

            if (window.ShowDialog() == true)
            {
                await LoadProductsAsync();
            }
        }

        private async void DeleteProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsDataGrid.SelectedItem is not Product selectedProduct)
            {
                MessageBox.Show("Выберите товар для удаления.");
                return;
            }

            var result = MessageBox.Show(
                $"Вы действительно хотите удалить товар «{selectedProduct.Name}»?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                await using var connection = Database.CreateConnection();
                await connection.OpenAsync();

                await using var transaction =
                    (SqlTransaction)await connection.BeginTransactionAsync();

                try
                {
                    const string checkSql = @"
                        SELECT COUNT(*)
                        FROM dbo.СоставЗаказа
                        WHERE Артикул = @Article;";

                    await using (var checkCommand =
                        new SqlCommand(checkSql, connection, transaction))
                    {
                        checkCommand.Parameters.AddWithValue(
                            "@Article", selectedProduct.Article);

                        int orderCount = Convert.ToInt32(
                            await checkCommand.ExecuteScalarAsync());

                        if (orderCount > 0)
                        {
                            await transaction.RollbackAsync();

                            MessageBox.Show(
                                "Нельзя удалить этот товар: он присутствует в истории заказов.",
                                "Удаление невозможно",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);

                            return;
                        }
                    }

                    const string deleteStockSql = @"
                        DELETE FROM dbo.Остатки
                        WHERE Артикул = @Article;";

                    await using (var stockCommand =
                        new SqlCommand(deleteStockSql, connection, transaction))
                    {
                        stockCommand.Parameters.AddWithValue(
                            "@Article", selectedProduct.Article);

                        await stockCommand.ExecuteNonQueryAsync();
                    }

                    const string deleteProductSql = @"
                        DELETE FROM dbo.Товары
                        WHERE Артикул = @Article;";

                    await using (var productCommand =
                        new SqlCommand(deleteProductSql, connection, transaction))
                    {
                        productCommand.Parameters.AddWithValue(
                            "@Article", selectedProduct.Article);

                        await productCommand.ExecuteNonQueryAsync();
                    }

                    await transaction.CommitAsync();

                    MessageBox.Show(
                        "Товар успешно удалён.",
                        "Готово",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    await LoadProductsAsync();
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
                    $"Ошибка удаления товара:\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
