using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SuperMarket
{
    internal class MySqlService
    {
        private readonly DatabaseConnection dbConnection = new DatabaseConnection();

        public class SearchResults
        {
            public List<Product> Products { get; set; } = new List<Product>();
            public List<Customer> Customers { get; set; } = new List<Customer>();
            public List<Order> Orders { get; set; } = new List<Order>();
            public List<Inventory> Inventory { get; set; } = new List<Inventory>();
        }
        /*
         * This method performs a keyword search across all main tables (products, customers, orders, inventory) 
         * using SQL LIKE queries, collects matching records into a SearchResults object, and returns it. 
         * It uses parameterized queries to safely search fields containing the keyword in each table.
         */

        public SearchResults KeywordSearchAll(string keyword)
        {
            var results = new SearchResults();
            using (var conn = dbConnection.GetConnection())
            {
                conn.Open();
                // Products
                string sqlProducts = "SELECT ProductID, ProductName, Category, Price FROM products WHERE ProductName LIKE @keyword OR Category LIKE @keyword";
                using (var cmd = new MySqlCommand(sqlProducts, conn))
                {
                    cmd.Parameters.AddWithValue("@keyword", $"%{keyword}%");
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            results.Products.Add(new Product
                            {
                                ProductID = reader.GetInt32("ProductID"),
                                ProductName = reader.GetString("ProductName"),
                                Category = reader.GetString("Category"),
                                Price = reader.GetDecimal("Price")
                            });
                        }
                    }
                }

                // Customers
                string sqlCustomers = "SELECT CustomerID, CustomerName, Phone, Address FROM customers WHERE CustomerName LIKE @keyword OR Phone LIKE @keyword OR Address LIKE @keyword";
                using (var cmd = new MySqlCommand(sqlCustomers, conn))
                {
                    cmd.Parameters.AddWithValue("@keyword", $"%{keyword}%");
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            results.Customers.Add(new Customer
                            {
                                CustomerID = reader.GetInt32("CustomerID"),
                                CustomerName = reader.GetString("CustomerName"),
                                Phone = reader.GetString("Phone"),
                                Address = reader.GetString("Address")
                            });
                        }
                    }
                }

                // Orders
                string sqlOrders = @"
                    SELECT OrderID, CustomerID, ProductID, Quantity, Amount
                    FROM orders
                    WHERE CAST(OrderID AS CHAR) LIKE @keyword
                    OR CAST(CustomerID AS CHAR) LIKE @keyword
                    OR CAST(ProductID AS CHAR) LIKE @keyword";
                using (var cmd = new MySqlCommand(sqlOrders, conn))
                {
                    cmd.Parameters.AddWithValue("@keyword", $"%{keyword}%");
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            results.Orders.Add(new Order
                            {
                                OrderID = reader.GetInt32("OrderID"),
                                CustomerID = reader.GetInt32("CustomerID"),
                                ProductID = reader.GetInt32("ProductID"),
                                Quantity = reader.GetDecimal("Quantity"),
                                Amount = reader.GetDecimal("Amount")
                            });
                        }
                    }
                }

                // Inventory
                string sqlInventory = @"
                    SELECT IID, ProductID, StockAdded, StockRemoved
                    FROM inventory
                    WHERE CAST(IID AS CHAR) LIKE @keyword
                    OR CAST(ProductID AS CHAR) LIKE @keyword";
                using (var cmd = new MySqlCommand(sqlInventory, conn))
                {
                    cmd.Parameters.AddWithValue("@keyword", $"%{keyword}%");
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            results.Inventory.Add(new Inventory
                            {
                                IID = reader.GetInt32("IID"),
                                ProductID = reader.GetInt32("ProductID"),
                                StockAdded = reader.GetDecimal("StockAdded"),
                                StockRemoved = reader.GetDecimal("StockRemoved")
                            });
                        }
                    }
                }
            }

            return results;
        }

        // Model Classes
        public class Product
        {
            public int ProductID { get; set; }
            public string ProductName { get; set; }
            public string Category { get; set; }
            public decimal Price { get; set; }
        }
        public class Customer
        {
            public int CustomerID { get; set; }
            public string CustomerName { get; set; }
            public string Phone { get; set; }
            public string Address { get; set; }
        }
        public class Order
        {
            public int OrderID { get; set; }
            public int CustomerID { get; set; }
            public int ProductID { get; set; }
            public decimal Quantity { get; set; }
            public decimal Amount { get; set; }
        }
        public class Inventory
        {
            public int IID { get; set; }
            public int ProductID { get; set; }
            public decimal StockAdded { get; set; }
            public decimal StockRemoved { get; set; }
        }
    }

}
