using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace SuperMarket
{
    internal class RedisHelper
    {
        private static ConnectionMultiplexer _redis;
        private static IDatabase _db;
        public static bool IsConnected => _redis != null && _redis.IsConnected && _db != null;

        // Initialize connection
        public static void Init(string connectionString = "localhost:6379")
        {
            if (_redis == null || !_redis.IsConnected)
            {
                _redis = ConnectionMultiplexer.Connect(connectionString);
                _db = _redis.GetDatabase();
                Console.WriteLine("✅ Redis connection successful");
            }
        }


        // Convert float[] to byte[]
        /*
         * Redis vector search requires the vector data in binary format (byte[]). 
         * Redis can't store or process raw float[] arrays directly, 
         * so converting to bytes ensures the data is stored and compared correctly.
         */
        private static byte[] FloatArrayToByteArray(float[] vector)
        {
            byte[] bytes = new byte[vector.Length * sizeof(float)];
            Buffer.BlockCopy(vector, 0, bytes, 0, bytes.Length);
            return bytes;
        }

        // Create Redisearch vector index — call only once
        public static void CreateProductIndex()
        {
            var server = _redis.GetServer(_redis.GetEndPoints()[0]);

            try
            {   //delete the existing vector index to ensures the index is fresh and matches the latest data structure
                server.Execute("FT.DROPINDEX", "product_idx", "DD"); //DD = delete document; 
            }
            catch { /* Ignore error if index does not exist */ }

            server.Execute("FT.CREATE", "product_idx",
                "ON", "HASH",
                "PREFIX", "1", "product:",
                "SCHEMA",
                "ProductName", "TEXT",
                "Category", "TEXT",
                "Price", "NUMERIC",
                "vector", "VECTOR", "FLAT", "6", //FLAT = searching by checking all vectors one by one; 6 is how many top matches to find when searching
                "TYPE", "FLOAT32",
                "DIM", "3072", //how long each vector is
                "DISTANCE_METRIC", "COSINE" //means measuring similarity by how close the angle is between two vectors (like how similar their direction is)
                );
            Console.WriteLine("✅ Product index has been created.");
        }

        public static void CreateCustomerIndex()
        {
            var server = _redis.GetServer(_redis.GetEndPoints()[0]);
            try
            {
                server.Execute("FT.DROPINDEX", "customer_idx", "DD");
            }
            catch { }
            server.Execute("FT.CREATE", "customer_idx",
                "ON", "HASH",
                "PREFIX", "1", "customer:",
                "SCHEMA",
                "CustomerName", "TEXT",
                "Phone", "TEXT",
                "Address", "TEXT",
                "vector", "VECTOR", "FLAT", "6",
                "TYPE", "FLOAT32",
                "DIM", "3072",   // adjust according to your embedding dimension
                "DISTANCE_METRIC", "COSINE"
            );
            Console.WriteLine("✅ Customer index created");
        }

        public static void CreateOrderIndex()
        {
            var server = _redis.GetServer(_redis.GetEndPoints()[0]);
            try
            {
                server.Execute("FT.DROPINDEX", "order_idx", "DD");
            }
            catch { }
            server.Execute("FT.CREATE", "order_idx",
                "ON", "HASH",
                "PREFIX", "1", "order:",
                "SCHEMA",
                "CustomerID", "NUMERIC",
                "ProductID", "NUMERIC",
                "Quantity", "NUMERIC",
                "Amount", "NUMERIC",
                "vector", "VECTOR", "FLAT", "6",
                "TYPE", "FLOAT32",
                "DIM", "3072",
                "DISTANCE_METRIC", "COSINE"
            );
            Console.WriteLine("✅ Order index created");
        }

        public static void CreateInventoryIndex()
        {
            var server = _redis.GetServer(_redis.GetEndPoints()[0]);
            try
            {
                server.Execute("FT.DROPINDEX", "inventory_idx", "DD");
            }
            catch { }
            server.Execute("FT.CREATE", "inventory_idx",
                "ON", "HASH",
                "PREFIX", "1", "inventory:",
                "SCHEMA",
                "ProductID", "NUMERIC",
                "StockAdded", "NUMERIC",
                "StockRemoved", "NUMERIC",
                "vector", "VECTOR", "FLAT", "6",
                "TYPE", "FLOAT32",
                "DIM", "3072",
                "DISTANCE_METRIC", "COSINE"
            );
            Console.WriteLine("✅ Inventory index created");
        }

        // Use Hash format to store product data and vectors.
        public static void SetProductHash(string productId, string productName, string category, decimal price, float[] vector)
        {
            byte[] vectorBytes = FloatArrayToByteArray(vector);
            
            HashEntry[] hashEntries = new HashEntry[]
            {
                new HashEntry("ProductName", productName),
                new HashEntry("Category", category),
                new HashEntry("Price", (double)price),
                new HashEntry("vector", vectorBytes)
            };

            _db.HashSet($"product:{productId}", hashEntries);
        }

        // Search for products with the most similar vectors.
        public static async Task<List<(string productId, double score)>> SearchSimilarProductsAsync(float[] queryVector, int topK = 5)
        {
            byte[] vectorBytes = FloatArrayToByteArray(queryVector);

            //Builds a KNN (k-nearest neighbors) query string to search the Redis vector index for the top K (=5) most similar items based on cosine similarity.
            string knnQuery = $"*=>[KNN {topK} @vector $vec_param AS vector_score]";

            //Sends this query to Redis
            var result = await _db.ExecuteAsync("FT.SEARCH", new object[]
            {
                "product_idx",
                knnQuery,
                "PARAMS", "2", "vec_param", vectorBytes,
                "SORTBY", "vector_score",
                "RETURN", "1", "vector_score",
                "DIALECT", "2"
            });

            //Redis returns a list of matching products and their similarity scores
            var arr = (RedisResult[])result;

            List<(string productId, double score)> list = new List<(string, double)>();

            for (int i = 1; i < arr.Length; i += 2)
            {
                string key = (string)arr[i];
                var fields = (RedisResult[])arr[i + 1];

                for (int j = 0; j < fields.Length; j += 2)
                {
                    string field = (string)fields[j];
                    if (field == "vector_score")
                    {
                        double score = double.Parse((string)fields[j + 1]);
                        list.Add((key, score));
                        break;
                    }
                }
            }

            return list;
        }
        /*
         * This method reads product information stored as a Redis hash and 
         * converts it into a Product object you can use in your program.
         */
        public static Product GetProductDetails(string redisKey)
        {
            var hashEntries = _db.HashGetAll(redisKey);
            var product = new Product();

            foreach (var entry in hashEntries)
            {
                switch (entry.Name)
                {
                    case "ProductName": product.ProductName = entry.Value; break;
                    case "Category": product.Category = entry.Value; break;
                    case "Price":
                        if (decimal.TryParse(entry.Value, out decimal price))
                            product.Price = price;
                        break;
                }
            }
            return product;
        }

        public class Product
        {
            public string ProductName { get; set; }
            public string Category { get; set; }
            public decimal Price { get; set; }
        }

        public static void SetCustomerHash(string customerId, string name, string phone, string address, float[] vector)
        {
            byte[] vectorBytes = FloatArrayToByteArray(vector);

            HashEntry[] entries = new HashEntry[]
            {
                new HashEntry("CustomerName", name),
                new HashEntry("Phone", phone),
                new HashEntry("Address", address),
                new HashEntry("vector", vectorBytes)
            };
            _db.HashSet($"customer:{customerId}", entries);
        }
        public class Customer
        {
            public string CustomerName { get; set; }
            public string Phone { get; set; }
            public string Address { get; set; }
        }
        public static async Task<List<(string customerId, double score)>> SearchSimilarCustomersAsync(float[] queryVector, int topK = 5)
        {
            byte[] vectorBytes = FloatArrayToByteArray(queryVector);

            string knnQuery = $"*=>[KNN {topK} @vector $vec_param AS vector_score]";

            var result = await _db.ExecuteAsync("FT.SEARCH", new object[]
            {
                "customer_idx",    // Redisearch index
                knnQuery,
                "PARAMS", "2", "vec_param", vectorBytes,
                "SORTBY", "vector_score",
                "RETURN", "1", "vector_score",
                "DIALECT", "2"
            });

            var arr = (RedisResult[])result;

            List<(string customerId, double score)> list = new List<(string, double)>();

            for (int i = 1; i < arr.Length; i += 2)
            {
                string key = (string)arr[i];
                var fields = (RedisResult[])arr[i + 1];

                for (int j = 0; j < fields.Length; j += 2)
                {
                    string field = (string)fields[j];
                    if (field == "vector_score")
                    {
                        double score = double.Parse((string)fields[j + 1]);
                        list.Add((key, score));
                        break;
                    }
                }
            }

            return list;
        }

        public static Customer GetCustomerDetails(string redisKey)
        {
            var hashEntries = _db.HashGetAll(redisKey);
            var customer = new Customer();

            foreach (var entry in hashEntries)
            {
                switch (entry.Name)
                {
                    case "CustomerName": customer.CustomerName = entry.Value; break;
                    case "Phone": customer.Phone = entry.Value; break;
                    case "Address": customer.Address = entry.Value; break;
                }
            }
            return customer;
        }
        
        public static void SetOrderHash(string orderId, int customerId, int productId, decimal quantity, decimal amount, float[] vector)
        {
            byte[] vectorBytes = FloatArrayToByteArray(vector);

            HashEntry[] entries = new HashEntry[]
            {
                new HashEntry("OrderID", orderId),       
                new HashEntry("CustomerID", customerId),
                new HashEntry("ProductID", productId),
                new HashEntry("Quantity", (double)quantity),
                new HashEntry("Amount", (double)amount),
                new HashEntry("vector", vectorBytes)
            };
            _db.HashSet($"order:{orderId}", entries);
        }
        public class Order
        {
            public int OrderID { get; set; }
            public int CustomerID { get; set; }
            public int ProductID { get; set; }
            public decimal Quantity { get; set; }
            public decimal Amount { get; set; }
        }

        public static async Task<List<(string orderId, double score)>> SearchSimilarOrdersAsync(float[] queryVector, int topK = 5)
        {
            byte[] vectorBytes = FloatArrayToByteArray(queryVector);

            string knnQuery = $"*=>[KNN {topK} @vector $vec_param AS vector_score]";

            var result = await _db.ExecuteAsync("FT.SEARCH", new object[]
            {
                "order_idx",  // order_idx
                knnQuery,
                "PARAMS", "2", "vec_param", vectorBytes,
                "SORTBY", "vector_score",
                "RETURN", "1", "vector_score",
                "DIALECT", "2"
            });

            var arr = (RedisResult[])result;

            List<(string orderId, double score)> list = new List<(string, double)>();

            for (int i = 1; i < arr.Length; i += 2)
            {
                string key = (string)arr[i];
                var fields = (RedisResult[])arr[i + 1];

                for (int j = 0; j < fields.Length; j += 2)
                {
                    string field = (string)fields[j];
                    if (field == "vector_score")
                    {
                        double score = double.Parse((string)fields[j + 1]);
                        list.Add((key, score));
                        break;
                    }
                }
            }

            return list;
        }

        public static Order GetOrderDetails(string redisKey)
        {
            var hashEntries = _db.HashGetAll(redisKey);
            var order = new Order();

            foreach (var entry in hashEntries)
            {
                switch (entry.Name)
                {
                    case "OrderID":
                        if (int.TryParse(entry.Value, out int orderId))
                            order.OrderID = orderId;
                        break;
                    case "CustomerID":
                        if (int.TryParse(entry.Value, out int customerId))
                            order.CustomerID = customerId;
                        break;
                    case "ProductID":
                        if (int.TryParse(entry.Value, out int productId))
                            order.ProductID = productId;
                        break;
                    case "Quantity":
                        if (decimal.TryParse(entry.Value, out decimal qty))
                            order.Quantity = qty;
                        break;
                    case "Amount":
                        if (decimal.TryParse(entry.Value, out decimal amount))
                            order.Amount = amount;
                        break;
                }
            }
            return order;
        }
        public static void AddOrderToCustomerOrders(int customerId, int orderId)
        {
            _db.SetAdd($"customer:{customerId}:orders", orderId);
        }

        public static void SetInventoryHash(string inventoryId, int productId, decimal stockAdded, decimal stockRemoved, decimal currentStock, float[] vector)
        {
            byte[] vectorBytes = FloatArrayToByteArray(vector);

            HashEntry[] entries = new HashEntry[]
             {
                new HashEntry("IID", inventoryId),
                new HashEntry("ProductID", productId),
                new HashEntry("StockAdded", (double)stockAdded),
                new HashEntry("StockRemoved", (double)stockRemoved),
                new HashEntry("CurrentStock", (double)currentStock),
                new HashEntry("vector", vectorBytes)
            };

            _db.HashSet($"inventory:{inventoryId}", entries);
        }

        public class Inventory
        {
            public int IID { get; set; }
            public int ProductID { get; set; }
            public decimal StockAdded { get; set; }
            public decimal StockRemoved { get; set; }
            public decimal CurrentStock { get; set; }
        }
        public static async Task<List<(string inventoryId, double score)>> SearchSimilarInventoryAsync(float[] queryVector, int topK = 5)
        {
            byte[] vectorBytes = FloatArrayToByteArray(queryVector);

            string knnQuery = $"*=>[KNN {topK} @vector $vec_param AS vector_score]";

            var result = await _db.ExecuteAsync("FT.SEARCH", new object[]
            {
                "inventory_idx",  // inventory_idx
                knnQuery,
                "PARAMS", "2", "vec_param", vectorBytes,
                "SORTBY", "vector_score",
                "RETURN", "1", "vector_score",
                "DIALECT", "2"
            });

            var arr = (RedisResult[])result;

            List<(string inventoryId, double score)> list = new List<(string, double)>();

            for (int i = 1; i < arr.Length; i += 2)
            {
                string key = (string)arr[i];
                var fields = (RedisResult[])arr[i + 1];

                for (int j = 0; j < fields.Length; j += 2)
                {
                    string field = (string)fields[j];
                    if (field == "vector_score")
                    {
                        double score = double.Parse((string)fields[j + 1]);
                        list.Add((key, score));
                        break;
                    }
                }
            }

            return list;
        }

        public static Inventory GetInventoryDetails(string redisKey)
        {
            var hashEntries = _db.HashGetAll(redisKey);
            var inventory = new Inventory();

            foreach (var entry in hashEntries)
            {
                switch (entry.Name)
                {
                    case "IID":
                        if (int.TryParse(entry.Value, out int iid))
                            inventory.IID = iid;
                        break;
                    case "ProductID":
                        if (int.TryParse(entry.Value, out int productId))
                            inventory.ProductID = productId;
                        break;
                    case "StockAdded":
                        if (decimal.TryParse(entry.Value, out decimal added))
                            inventory.StockAdded = added;
                        break;
                    case "StockRemoved":
                        if (decimal.TryParse(entry.Value, out decimal removed))
                            inventory.StockRemoved = removed;
                        break;
                    case "CurrentStock":
                        if (decimal.TryParse(entry.Value, out decimal current))
                            inventory.CurrentStock = current;
                        break;
                }
            }
            return inventory;
        }
    }

}
