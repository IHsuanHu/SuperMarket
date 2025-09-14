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
    public partial class Product : Form
    {
        private DataTable dataTableall;
        private DataTable curdata;
        private int pageSize = 5;
        private int pageIndex = 0;
        public Product()
        {
            InitializeComponent();
        }

        private void Insert(object sender, EventArgs e)
        {
            int productid = int.Parse(insertid.Text);
            string productname = insertname.Text;
            string category = insertcat.Text;
            decimal price = decimal.Parse(insertprice.Text);

            string query = "INSERT INTO products (ProductID, ProductName, Category, Price) VALUES (@ProductID, @ProductName, @Category, @Price)";
            using (MySqlConnection conn = new DatabaseConnection().GetConnection())
            {
                conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ProductID", productid);
                    cmd.Parameters.AddWithValue("@ProductName", productname);
                    cmd.Parameters.AddWithValue("@Category", category);
                    cmd.Parameters.AddWithValue("@Price", price);
                    cmd.ExecuteNonQuery();

                }
            }
            MessageBox.Show("Record Inserted Successfully");
            insertid.Text = "";
            insertname.Text = "";
            insertcat.Text = "";
            insertprice.Text = "";
            ProductData();
        }

        private void ShowPage()
        {
            if (curdata == null) return;

            int total = curdata.Rows.Count;
            int pages = (pageSize > 0) ? (int)Math.Ceiling(total / (double)pageSize) : 1;
            if (pages < 1) pages = 1;

            if (pageIndex < 0) pageIndex = 0;
            if (pageIndex > pages - 1) pageIndex = pages - 1;

            int start = pageIndex * pageSize;
            int end = Math.Min(start + pageSize, total);

     
            DataTable pageTable = curdata.Clone();
            for (int i = start; i < end; i++)
                pageTable.ImportRow(curdata.Rows[i]);

            dataGridView1.DataSource = pageTable;

            if (prev != null) prev.Enabled = pageIndex > 0;
            if (next != null) next.Enabled = pageIndex < pages -1;

        }

        private void Textsearch(object sender, EventArgs e)
        {
            if (dataTableall == null) return;
            string kw = txtsearch.Text.Trim().Replace("'", "''");
            DataView view = new DataView(dataTableall);
            if (string.IsNullOrEmpty(kw))
            {
                view.RowFilter = "";
            } else
            {
                view.RowFilter =
            $"ProductName LIKE '%{kw}%' OR " +
            $"Category LIKE '%{kw}%' OR " +
            $"Convert(ProductID, 'System.String') LIKE '%{kw}%' OR " +
            $"Convert(Price, 'System.String') LIKE '%{kw}%'";
            }
            curdata = view.ToTable().Copy();
            curdata.CaseSensitive = false;

            pageIndex = 0;
            ShowPage();
        }

        private void ProductData()
        {
            String query = "SELECT * FROM products";
            using (MySqlConnection conn = new DatabaseConnection().GetConnection())
            {
                conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
                    {
                        dataTableall = new DataTable();
                        dataTableall.CaseSensitive = false;
                        adapter.Fill(dataTableall);
                     
                    }
                }
            }
            curdata = dataTableall.Copy();
            curdata.CaseSensitive = false;
            pageIndex = 0;
            ShowPage();
        }

        private void Update(object sender, EventArgs e)
        {
            int productid = int.Parse(updateid.Text);
            string productname = updatename.Text;
            string category = updatecat.Text;
            decimal price = decimal.Parse(updateprice.Text);

            string query = "UPDATE products SET ProductName=@ProductName, Category=@Category, Price=@Price WHERE ProductID=@ProductID";
            using (MySqlConnection conn = new DatabaseConnection().GetConnection())
            {
                conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ProductID", productid);
                    cmd.Parameters.AddWithValue("@ProductName", productname);
                    cmd.Parameters.AddWithValue("@Category", category);
                    cmd.Parameters.AddWithValue("@Price", price);
                    cmd.ExecuteNonQuery();

                }
            }
            MessageBox.Show("Record Updated Successfully");
            updateid.Text = "";
            updatename.Text = "";
            updatecat.Text = "";
            updateprice.Text = "";
            ProductData();
        }

        private void Delete(object sender, EventArgs e)
        {
            int productid = int.Parse(deleteid.Text);
        
            string query = "DELETE from products WHERE ProductID=@ProductID";
            using (MySqlConnection conn = new DatabaseConnection().GetConnection())
            {
                conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ProductID", productid);
                   
                    cmd.ExecuteNonQuery();

                }
            }
            MessageBox.Show("Record Deleted Successfully");
            deleteid.Text = "";
            ProductData();
        }

        private void Product_Load(object sender, EventArgs e)
        {
            ProductData();
            pagesiz.Items.Clear();
            pagesiz.Items.AddRange(new object[] { 5, 10, 20 });
            pagesiz.SelectedItem = 5;
        }

        private void Clean(object sender, EventArgs e)
        {
            dataGridView1.DataSource = null;
        }

        private void pagesiz_SelectedIndexChanged(object sender, EventArgs e)
        {
            int size;
            if (int.TryParse(Convert.ToString(pagesiz.SelectedItem), out size) && size > 0)
            {
                pageSize = size;
                pageIndex = 0;
                ShowPage();
            }
        }
        private int TotalPages()
        {
            if (curdata == null) return 1;
            if (pageSize <= 0) return 1;
            return (int)Math.Ceiling(curdata.Rows.Count / (double)pageSize);
        }

        private void Prev_Click(object sender, EventArgs e)
        {
            if (pageIndex >  0) { pageIndex--; ShowPage(); }
        }

        private void Next_Click(object sender, EventArgs e)
        {
            int pages = TotalPages();
            if (pageIndex < pages -1) { pageIndex++; ShowPage(); }
        }
    }
}
