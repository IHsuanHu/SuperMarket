using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SuperMarket
{
    internal static class Program
    {
        public static bool UseRedis = true;
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            try
            {
                RedisHelper.Init("localhost:6379");
                if (RedisHelper.IsConnected)
                {
                   
                    RedisHelper.CreateProductIndex();
                    RedisHelper.CreateCustomerIndex();
                    RedisHelper.CreateOrderIndex();
                    RedisHelper.CreateInventoryIndex();
                    UseRedis = true;
                }
                else
                {
                   UseRedis = false;
                }

            }
            catch (RedisConnectionException ex)
            {
                MessageBox.Show(
                    "Redis Connection Failed, the system will use MySQL Keyword Search Mode instead.\n\n" +ex.Message,
                    "Connection Warning",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                UseRedis = false; // fallback to mysql 
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }
    }
}
