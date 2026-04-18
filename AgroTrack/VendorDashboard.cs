using System;
using System.Security.Cryptography;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class VendorDashboard : Form
    {
        string username;
        public VendorDashboard(string username)
        {
            InitializeComponent();
            this.username = username;
            lblUsername.Text = username;    
            lbldate.Text = DateTime.Now.ToString("dd/MM/yyyy");
        }

        private void VendorDashboard_Load(object sender, EventArgs e)
        {
            // Populate comboRole options
            comboRole.Items.Clear();
            comboRole.Items.AddRange(new string[] { "Select Menu", "Marketplace", "Inventory", "Sales", "Profile" });
            comboRole.SelectedIndex = 0; // Default selection
        }

        private void comboRole_SelectedIndexChanged(object sender, EventArgs e)
        {
            panel1.Controls.Clear();

            Form formToShow = null;
            switch (comboRole.SelectedItem.ToString())
            {
                case "Marketplace":
                    formToShow = new ProductMarketplace(username);
                    break;
                case "Inventory":
                    formToShow = new VendorInventory(username);
                    break;
                case "Sales":
                    formToShow = new VendorSales(username); 
                    break;
                case "Profile":
                    formToShow = new Profile(username);
                    break;
            }

            if (formToShow != null)
            {
                formToShow.TopLevel = false;
                formToShow.FormBorderStyle = FormBorderStyle.None;
                formToShow.Dock = DockStyle.Fill;
                panel1.Controls.Add(formToShow);
                formToShow.Show();
            }
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            Login login = new Login();
            login.Show();
            this.Hide();
        }
    }
}
