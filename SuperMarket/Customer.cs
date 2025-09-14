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
    public partial class Customer : Form
    {
        public Customer()
        {
            InitializeComponent();
        }

        private void Insert(object sender, EventArgs e)
        {
            int customerid = int.Parse(insertid.Text);
            string customername = insertname.Text;
            string phone = insertphone.Text;
            string address = insertaddress.Text;

            string query = "INSERT INTO customers (CustomerID, CustomerName, Phone, Address) VALUES (@CustomerID, @CustomerName, @Phone, @Address)";
            using (MySqlConnection conn = new DatabaseConnection().GetConnection())
            {
                conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@CustomerID", customerid);
                    cmd.Parameters.AddWithValue("@CustomerName", customername);
                    cmd.Parameters.AddWithValue("@Phone", phone);
                    cmd.Parameters.AddWithValue("@Address", address);
                    cmd.ExecuteNonQuery();

                }
            }
            MessageBox.Show("Record Inserted Successfully");
            CustomerData();
        }

        private void CustomerData()
        {
            String query = "SELECT * FROM customers";
            using (MySqlConnection conn = new DatabaseConnection().GetConnection())
            {
                conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
                    {
                        DataTable dataTable = new DataTable();
                        adapter.Fill(dataTable);
                        dataGridView1.DataSource = dataTable;
                    }
                }
            }
        }

        private void Update(object sender, EventArgs e)
        {
            int customerid = int.Parse(updateid.Text);
            string customername = updatename.Text;
            string phone = updatephone.Text;
            string address = updateaddress.Text;

            string query = "UPDATE customers SET CustomerName=@CustomerName, Phone=@Phone, Address=@Address WHERE CustomerID=@CustomerID";
            using (MySqlConnection conn = new DatabaseConnection().GetConnection())
            {
                conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@CustomerID", customerid);
                    cmd.Parameters.AddWithValue("@CustomerName", customername);
                    cmd.Parameters.AddWithValue("@Phone", phone);
                    cmd.Parameters.AddWithValue("@Address", address);
                    cmd.ExecuteNonQuery();

                }
            }
            MessageBox.Show("Record Updated Successfully");
            CustomerData();
        }

        private void Delete(object sender, EventArgs e)
        {
            int customerid = int.Parse(deleteid.Text);
         
            string query = "DELETE FROM customers WHERE CustomerID=@CustomerID";
            using (MySqlConnection conn = new DatabaseConnection().GetConnection())
            {
                conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@CustomerID", customerid);
               
                    cmd.ExecuteNonQuery();

                }
            }
            MessageBox.Show("Record Deleted Successfully");
            CustomerData();
        }

        private void Customer_Load(object sender, EventArgs e)
        {
            CustomerData();
        }

        private void Clean(object sender, EventArgs e)
        {
            dataGridView1.DataSource = null;
        }
    }
}
