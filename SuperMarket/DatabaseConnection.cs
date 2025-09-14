using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MySql.Data.MySqlClient;

namespace SuperMarket
{
    internal class DatabaseConnection
    {
        private readonly string connectionString = "Server=127.0.0.1;Database=marketdb;Uid=root;Pwd=root";

        public MySqlConnection GetConnection()
        {
            return new MySqlConnection(connectionString);
        }
    }
}
