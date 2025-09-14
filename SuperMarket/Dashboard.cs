using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace SuperMarket
{
    public partial class Dashboard : Form
    {
        private DatabaseConnection dbConnection = new DatabaseConnection();
        public Dashboard()
        {
            InitializeComponent();
        }

        private void Dashboard_Load(object sender, EventArgs e)
        {
            Display1();
            Display2();
            Display3();
        }

        private void Display1()
        {
            using (MySqlConnection connection = dbConnection.GetConnection())
            {
                try
                {
                    connection.Open();
                    //SQL to count rows in the table
                    string query = "SELECT COUNT(*) from products";
                    using (MySqlCommand cmd = new MySqlCommand(query, connection))
                    {
                        int count = Convert.ToInt32(cmd.ExecuteScalar());
                        lblCount1.Text = "Total Products: " + count.ToString();
                    }

                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error:" + ex.Message);
                }
            }
        }

        private void Display2()
        {
            using (MySqlConnection connection = dbConnection.GetConnection())
            {
                try
                {
                    connection.Open();
                    //SQL to count rows in the table
                    string query = "SELECT COUNT(*) from customers";
                    using (MySqlCommand cmd = new MySqlCommand(query, connection))
                    {
                        int count = Convert.ToInt32(cmd.ExecuteScalar());
                        lblCount2.Text = "Total Customers: " + count.ToString();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error:" + ex.Message);
                }
            }
        }
        private void Display3()
        {
            using (MySqlConnection connection = dbConnection.GetConnection())
            {
                try
                {
                    connection.Open();
                    //SQL to count rows in the table
                    string query = "SELECT COUNT(*) from orders";
                    using (MySqlCommand cmd = new MySqlCommand(query, connection))
                    {
                        int count = Convert.ToInt32(cmd.ExecuteScalar());
                        lblCount3.Text = "Total Orders: " + count.ToString();
                    }

                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error:" + ex.Message);
                }
            }
        }
    }
}
