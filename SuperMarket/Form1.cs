using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Net.Mime.MediaTypeNames;

namespace SuperMarket
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
            textBox1.KeyDown += TextBoxes_KeyDown;
            textBox2.KeyDown += TextBoxes_KeyDown;
        }
        private void TextBoxes_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true; // Prevent the system from making a beep sound or inserting a new line
                btnLogin.PerformClick();   // Simulates a button click, which triggers the button’s Click event. This event then calls the btnLogin_Click event handler
            }
        }
        private void btnLogin_Click(object sender, EventArgs e)
        {
            if( string.IsNullOrWhiteSpace(textBox1.Text) ||  string.IsNullOrWhiteSpace(textBox2.Text))
            {
                MessageBox.Show("Please enter all fields.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Hardcoded credentials
            string correctUsername = "admin";
            string correctPassword = "password";

            //Check credentials
            if (textBox1.Text == correctUsername && textBox2.Text == correctPassword)
            {
                //MessageBox.Show("Login Successful!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Market mt = new Market();
                mt.Show();
                // Login form is the main form started by the application, closing the login form would cause the whole application to exit. 
                // Hence, hiding the login form keeps the application running and just makes the login window invisible, 
                this.Hide();
            }
            else
            {
                MessageBox.Show("Invalid username or password.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);

            }
        }
    }
}
