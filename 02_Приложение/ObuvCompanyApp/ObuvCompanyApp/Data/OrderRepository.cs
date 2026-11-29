
using Microsoft.Data.SqlClient;
using ObuvCompanyApp.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ObuvCompanyApp.Data
{
    public class OrderRepository
    {
        // Получение списка заказов
        public async Task<List<Order>> GetOrdersAsync()
        {
            var orders = new Dictionary<int, Order>();

            const string sql = @"
                SELECT
                    z.IDЗаказа,
                    z.IDКлиента,
                    c.ФИО,
                    z.ДатаЗаказа,
                    sz.Артикул,
                    r.Размер,
                    sz.Количество,
                    sz.ЦенаНаМоментЗаказа
                FROM dbo.Заказы z
                INNER JOIN dbo.Клиенты c
                    ON z.IDКлиента = c.IDКлиента
                LEFT JOIN dbo.СоставЗаказа sz
                    ON z.IDЗаказа = sz.IDЗаказа
                LEFT JOIN dbo.Размеры r
                    ON sz.IDРазмер = r.IDРазмер
                ORDER BY z.ДатаЗаказа DESC;";

            await using var connection = Database.CreateConnection();
            await connection.OpenAsync();

            await using var command = new SqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                int orderId = reader.GetInt32(0);

                if (!orders.TryGetValue(orderId, out var order))
                {
                    order = new Order
                    {
                        OrderId = orderId,
                        ClientId = reader.GetInt32(1),
                        ClientName = reader.GetString(2),
                        OrderDate = reader.GetDateTime(3)
                    };

                    orders.Add(orderId, order);
                }

                if (!reader.IsDBNull(4))
                {
                    order.Items.Add(new OrderItem
                    {
                        Article = reader.GetString(4),
                        Size = reader.GetDecimal(5),
                        Quantity = reader.GetInt32(6),
                        Price = reader.GetDecimal(7)
                    });
                }
            }

            return new List<Order>(orders.Values);
        }

        // Редактирование заказа
        public async Task UpdateOrderAsync(
            int orderId,
            int clientId,
            List<OrderEditItem> items)
        {
            if (items == null || items.Count == 0)
                throw new Exception("В заказе должна быть хотя бы одна позиция.");

            await using var connection = Database.CreateConnection();
            await connection.OpenAsync();

            await using var transaction =
                (SqlTransaction)await connection.BeginTransactionAsync();

            try
            {
                // Проверяем существование заказа
                const string checkOrderSql = @"
                    SELECT COUNT(*)
                    FROM dbo.Заказы
                    WHERE IDЗаказа = @OrderId;";

                await using (var command = new SqlCommand(
                    checkOrderSql, connection, transaction))
                {
                    command.Parameters.AddWithValue("@OrderId", orderId);

                    int count = Convert.ToInt32(
                        await command.ExecuteScalarAsync());

                    if (count != 1)
                        throw new Exception("Заказ не найден.");
                }

                // Возвращаем товары старого заказа на склад
                const string restoreStockSql = @"
                    UPDATE o
                    SET o.Количество = o.Количество + s.Количество
                    FROM dbo.Остатки o
                    INNER JOIN dbo.СоставЗаказа s
                        ON o.Артикул = s.Артикул
                       AND o.IDРазмер = s.IDРазмер
                    WHERE s.IDЗаказа = @OrderId;";

                await using (var command = new SqlCommand(
                    restoreStockSql, connection, transaction))
                {
                    command.Parameters.AddWithValue("@OrderId", orderId);
                    await command.ExecuteNonQueryAsync();
                }

                // Удаляем старый состав заказа
                const string deleteItemsSql = @"
                    DELETE FROM dbo.СоставЗаказа
                    WHERE IDЗаказа = @OrderId;";

                await using (var command = new SqlCommand(
                    deleteItemsSql, connection, transaction))
                {
                    command.Parameters.AddWithValue("@OrderId", orderId);
                    await command.ExecuteNonQueryAsync();
                }

                // Обновляем клиента заказа
                const string updateOrderSql = @"
                    UPDATE dbo.Заказы
                    SET IDКлиента = @ClientId
                    WHERE IDЗаказа = @OrderId;";

                await using (var command = new SqlCommand(
                    updateOrderSql, connection, transaction))
                {
                    command.Parameters.AddWithValue("@ClientId", clientId);
                    command.Parameters.AddWithValue("@OrderId", orderId);

                    await command.ExecuteNonQueryAsync();
                }

                // Списываем новое количество товаров со склада
                const string updateStockSql = @"
                    UPDATE dbo.Остатки
                    SET Количество = Количество - @Quantity
                    WHERE Артикул = @Article
                      AND IDРазмер = @SizeId
                      AND Количество >= @Quantity;";

                // Добавляем новые позиции в заказ
                const string insertItemSql = @"
                    INSERT INTO dbo.СоставЗаказа
                    (
                        IDЗаказа,
                        Артикул,
                        IDРазмер,
                        Количество,
                        ЦенаНаМоментЗаказа
                    )
                    VALUES
                    (
                        @OrderId,
                        @Article,
                        @SizeId,
                        @Quantity,
                        @Price
                    );";

                foreach (var item in items)
                {
                    if (item.Quantity <= 0)
                        throw new Exception("Количество товара должно быть больше нуля.");

                    if (item.Price < 0)
                        throw new Exception("Цена товара не может быть отрицательной.");

                    await using (var command = new SqlCommand(
                        updateStockSql, connection, transaction))
                    {
                        command.Parameters.AddWithValue(
                            "@Quantity", item.Quantity);

                        command.Parameters.AddWithValue(
                            "@Article", item.Article);

                        command.Parameters.AddWithValue(
                            "@SizeId", item.SizeId);

                        int affected = await command.ExecuteNonQueryAsync();

                        if (affected != 1)
                        {
                            throw new Exception(
                                $"Недостаточно товара на складе или размер не найден: {item.Article}, размер ID {item.SizeId}.");
                        }
                    }

                    await using (var command = new SqlCommand(
                        insertItemSql, connection, transaction))
                    {
                        command.Parameters.AddWithValue("@OrderId", orderId);
                        command.Parameters.AddWithValue("@Article", item.Article);
                        command.Parameters.AddWithValue("@SizeId", item.SizeId);
                        command.Parameters.AddWithValue("@Quantity", item.Quantity);
                        command.Parameters.AddWithValue("@Price", item.Price);

                        await command.ExecuteNonQueryAsync();
                    }
                }

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // Удаление заказа с возвратом товаров на склад
        public async Task<bool> DeleteOrderAsync(int orderId)
        {
            await using var connection = Database.CreateConnection();
            await connection.OpenAsync();

            await using var transaction =
                (SqlTransaction)await connection.BeginTransactionAsync();

            try
            {
                const string selectSql = @"
                    SELECT
                        Артикул,
                        IDРазмер,
                        Количество
                    FROM dbo.СоставЗаказа
                    WHERE IDЗаказа = @OrderId;";

                var items = new List<(string Article, int SizeId, int Quantity)>();

                await using (var command = new SqlCommand(
                    selectSql, connection, transaction))
                {
                    command.Parameters.AddWithValue("@OrderId", orderId);

                    await using var reader = await command.ExecuteReaderAsync();

                    while (await reader.ReadAsync())
                    {
                        items.Add((
                            reader.GetString(0),
                            reader.GetInt32(1),
                            reader.GetInt32(2)
                        ));
                    }
                }

                const string updateStockSql = @"
                    UPDATE dbo.Остатки
                    SET Количество = Количество + @Quantity
                    WHERE Артикул = @Article
                      AND IDРазмер = @SizeId;";

                foreach (var item in items)
                {
                    await using var command = new SqlCommand(
                        updateStockSql, connection, transaction);

                    command.Parameters.AddWithValue(
                        "@Quantity", item.Quantity);

                    command.Parameters.AddWithValue(
                        "@Article", item.Article);

                    command.Parameters.AddWithValue(
                        "@SizeId", item.SizeId);

                    int affected = await command.ExecuteNonQueryAsync();

                    if (affected != 1)
                    {
                        throw new Exception(
                            $"Не удалось восстановить остаток товара {item.Article}.");
                    }
                }

                const string deleteItemsSql = @"
                    DELETE FROM dbo.СоставЗаказа
                    WHERE IDЗаказа = @OrderId;";

                await using (var command = new SqlCommand(
                    deleteItemsSql, connection, transaction))
                {
                    command.Parameters.AddWithValue("@OrderId", orderId);
                    await command.ExecuteNonQueryAsync();
                }

                const string deleteOrderSql = @"
                    DELETE FROM dbo.Заказы
                    WHERE IDЗаказа = @OrderId;";

                int deleted;

                await using (var command = new SqlCommand(
                    deleteOrderSql, connection, transaction))
                {
                    command.Parameters.AddWithValue("@OrderId", orderId);
                    deleted = await command.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();

                return deleted == 1;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }

    // Модель позиции для редактирования заказа
    public class OrderEditItem
    {
        public string Article { get; set; } = "";
        public int SizeId { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
    }
}
