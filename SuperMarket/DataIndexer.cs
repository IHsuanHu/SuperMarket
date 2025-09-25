using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SuperMarket
{
    internal class DataIndexer
    {
        private readonly DatabaseConnection dbConnection;
        private readonly EmbeddingService embeddingService;

        public DataIndexer(DatabaseConnection dbConnection, EmbeddingService embeddingService)
        {
            this.dbConnection = dbConnection;
            this.embeddingService = embeddingService;
        }
        private Dictionary<string, float[]> embeddingCache = new Dictionary<string, float[]>();
        private SemaphoreSlim semaphore = new SemaphoreSlim(1);

        /*
         * This method reads all product records from a MySQL database, 
         * generates embedding vectors for each product's descriptive text, 
         * and stores both the product information and the embedding vector into Redis as a hash.
         */
        public async Task IndexProductsToRedisAsync()
        {
            using (MySqlConnection conn = dbConnection.GetConnection())
            {
                await conn.OpenAsync();
                using (MySqlCommand cmd = new MySqlCommand("SELECT ProductID, ProductName, Category, Price FROM products", conn))
                {
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            int productId = reader.GetInt32(reader.GetOrdinal("ProductID"));
                            string productName = reader.GetString(reader.GetOrdinal("ProductName"));
                            string category = reader.GetString(reader.GetOrdinal("Category"));
                            decimal price = reader.GetDecimal(reader.GetOrdinal("Price"));

                            string redisKey = productId.ToString();

                            //Combines product details into a string like "Apple, category: Fruit, price: 1.20".
                            string text = $"{productName}, category: {category}, price: {price}";
                            var vector = await embeddingService.GetEmbeddingAsync(text);
                            

                            // Write into Redis Hash: product information plus embedding vector
                            RedisHelper.SetProductHash(redisKey, productName, category, price, vector);
                        }
                    }
                }
            }
        }

        public async Task IndexCustomersToRedisAsync()
        {
            using (MySqlConnection conn = dbConnection.GetConnection())
            {
                await conn.OpenAsync();
                using (MySqlCommand cmd = new MySqlCommand("SELECT CustomerID, CustomerName, Phone, Address FROM customers", conn))
                {
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            int customerId = reader.GetInt32(reader.GetOrdinal("CustomerID"));
                            string customerName = reader.GetString(reader.GetOrdinal("CustomerName"));
                            string phone = reader.GetString(reader.GetOrdinal("Phone"));
                            string address = reader.GetString(reader.GetOrdinal("Address"));

                            string redisKey = customerId.ToString();

                            //Use a shared function to get embeddings that automatically handles caching and rate limiting.
                            string text = $"{customerName}, phone: {phone}, address: {address}";
                            var vector = await embeddingService.GetEmbeddingAsync(text);

                            // Save to Redis
                            RedisHelper.SetCustomerHash(redisKey, customerName, phone, address, vector);
                        }
                    }
                }
            }
        }

        public async Task IndexOrdersToRedisAsync()
        {
            using (MySqlConnection conn = dbConnection.GetConnection())
            {
                await conn.OpenAsync();
                using (MySqlCommand cmd = new MySqlCommand("SELECT OrderID, CustomerID, ProductID, Quantity, Amount FROM orders", conn))
                {
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            int orderId = reader.GetInt32(reader.GetOrdinal("OrderID"));
                            int customerId = reader.GetInt32(reader.GetOrdinal("CustomerID"));
                            int productId = reader.GetInt32(reader.GetOrdinal("ProductID"));
                            decimal quantity = reader.GetDecimal(reader.GetOrdinal("Quantity"));
                            decimal amount = reader.GetDecimal(reader.GetOrdinal("Amount"));

                            string redisKey = orderId.ToString();
                            
                            //Use a shared function to get embeddings that automatically handles caching and rate limiting.
                            string text = $"CustomerID: {customerId}, ProductID: {productId}, Quantity: {quantity}, Amount: {amount}";
                            var vector = await embeddingService.GetEmbeddingAsync(text);

                            // Save to Redis
                            RedisHelper.SetOrderHash(redisKey, customerId, productId, quantity, amount, vector);

                            // can also create an order index, for example, a collection of orders per customer.
                            //RedisHelper.AddOrderToCustomerOrders(customerId, orderId);
                        }
                    }
                }
            }
        }

        public async Task IndexInventoryToRedisAsync()
        {
            using (MySqlConnection conn = dbConnection.GetConnection())
            {
                await conn.OpenAsync();
                using (MySqlCommand cmd = new MySqlCommand("SELECT IID, ProductID, StockAdded, StockRemoved FROM inventory", conn))
                {
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            int inventoryId = reader.GetInt32(reader.GetOrdinal("IID"));
                            int productId = reader.GetInt32(reader.GetOrdinal("ProductID"));
                            decimal stockAdded = reader.GetDecimal(reader.GetOrdinal("StockAdded"));
                            decimal stockRemoved = reader.GetDecimal(reader.GetOrdinal("StockRemoved"));

                            decimal currentStock = stockAdded - stockRemoved;

                            string redisKey = inventoryId.ToString();
                            //Use a shared function to get embeddings that automatically handles caching and rate limiting.
                            string text = $"ProductID: {productId}, StockAdded: {stockAdded}, StockRemoved: {stockRemoved}, CurrentStock: {currentStock}";
                            var vector = await embeddingService.GetEmbeddingAsync(text);

                            // Store into Redis (send multiple embeddings).
                            RedisHelper.SetInventoryHash(redisKey, productId, stockAdded, stockRemoved, currentStock, vector);

                        }
                    }
                }
            }
        }

    }

}