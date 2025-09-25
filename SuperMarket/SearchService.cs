using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SuperMarket
{
    internal class SearchService
    {
        private bool UseRedis => Program.UseRedis;
        private readonly MySqlService mySqlService = new MySqlService();
        private readonly EmbeddingService embeddingService = new EmbeddingService();

        /*
         * This method attempts to search data using vector similarity in Redis first. 
         * If Redis is disabled or fails, it falls back to keyword search in MySQL.
         */
        public async Task<string> SearchAsync(string userInput)
        {
            if (!Program.UseRedis)
                return FormatResultsAsString(mySqlService.KeywordSearchAll(userInput));

            try
            {
                float[] queryVector = await embeddingService.GetEmbeddingAsync(userInput);
                var sb = new StringBuilder();

                // Search Product
                var productResults = await RedisHelper.SearchSimilarProductsAsync(queryVector, 5);
                if (productResults != null && productResults.Count > 0)
                {
                    sb.AppendLine("Products:");
                    foreach (var r in productResults)
                    {
                        var product = RedisHelper.GetProductDetails(r.productId);
                        sb.AppendLine($"- ProductName: {product.ProductName}, Category: {product.Category}, Price: {product.Price}");
                    }
                }

                // Search Customer
                var customerResults = await RedisHelper.SearchSimilarCustomersAsync(queryVector, 5);
                if (customerResults != null && customerResults.Count > 0)
                {
                    sb.AppendLine("Customers:");
                    foreach (var r in customerResults)
                    {
                        var customer = RedisHelper.GetCustomerDetails(r.customerId);
                        sb.AppendLine($"- CustomerName: {customer.CustomerName}, Phone: {customer.Phone}, Address: {customer.Address}");
                    }
                }

                // Search Order
                var orderResults = await RedisHelper.SearchSimilarOrdersAsync(queryVector, 5);
                if (orderResults != null && orderResults.Count > 0)
                {
                    sb.AppendLine("Orders:");
                    foreach (var r in orderResults)
                    {
                        var order = RedisHelper.GetOrderDetails(r.orderId);
                        sb.AppendLine($"- OrderID: {order.OrderID}, CustomerID: {order.CustomerID}, ProductID: {order.ProductID}, Quantity: {order.Quantity}, Amount: {order.Amount}");
                    }
                }

                // Search Inventory 
                var inventoryResults = await RedisHelper.SearchSimilarInventoryAsync(queryVector, 5);
                if (inventoryResults != null && inventoryResults.Count > 0)
                {
                    sb.AppendLine("Inventory:");
                    foreach (var r in inventoryResults)
                    {
                        var inventory = RedisHelper.GetInventoryDetails(r.inventoryId);
                        sb.AppendLine($"- IID: {inventory.IID}, ProductID: {inventory.ProductID}, StockAdded: {inventory.StockAdded}, StockRemoved: {inventory.StockRemoved}, CurrentStock: {inventory.CurrentStock}");
                    }
                }

                if (sb.Length == 0)
                    return "No relevant data found.";

                return sb.ToString();
            }
            catch
            {
                Program.UseRedis = false; // Switch to MySQL when Redis is down
                return FormatResultsAsString(mySqlService.KeywordSearchAll(userInput));
            }
        }
        /*
         * This method converts a SearchResults object (containing lists of Products, Customers, Orders, and Inventory items) into a formatted string for display.
         */
        private string FormatResultsAsString(MySqlService.SearchResults results)
        {
            var sb = new StringBuilder();

            if (results.Products.Count > 0)
            {
                sb.AppendLine("Products:");
                foreach (var p in results.Products)
                {
                    sb.AppendLine($"- ProductName: {p.ProductName}, Category: {p.Category}, Price: {p.Price}");
                }
            }

            if (results.Customers.Count > 0)
            {
                sb.AppendLine("Customers:");
                foreach (var c in results.Customers)
                {
                    sb.AppendLine($"- CustomerName: {c.CustomerName}, Phone: {c.Phone}, Address: {c.Address}");
                }
            }

            if (results.Orders.Count > 0)
            {
                sb.AppendLine("Orders:");
                foreach (var o in results.Orders)
                {
                    sb.AppendLine($"- OrderID: {o.OrderID}, ProductID: {o.ProductID}, Quantity: {o.Quantity}, Amount: {o.Amount}");
                }
            }

            if (results.Inventory.Count > 0)
            {
                sb.AppendLine("Inventory:");
                foreach (var i in results.Inventory)
                {
                    sb.AppendLine($"- IID: {i.IID}, ProductID: {i.ProductID}, StockAdded: {i.StockAdded}, StockRemoved: {i.StockRemoved}");
                }
            }

            if (sb.Length == 0)
                return "No relevant data found.";

            return sb.ToString();
        }
    }

}
