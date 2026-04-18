using System;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class AdminDashboard : Form
    {
        string username;
        public AdminDashboard(string username)
        {
            InitializeComponent();
            this.username = username;
        }

        private void AdminDashboard_Load(object sender, EventArgs e)
        {
            lblUsername.Text = username;
            lblDate.Text = DateTime.Now.ToString("dd/MM/yyyy");

            // Populate comboRole
            comboRole.Items.Clear();
            comboRole.Items.Add("Select Menu");
            comboRole.Items.Add("User Management");
            comboRole.Items.Add("Product Management");
            comboRole.SelectedIndex = 0; // Default selection
        }

        private void comboRole_SelectedIndexChanged(object sender, EventArgs e)
        {
            panel1.Controls.Clear();

            if (comboRole.SelectedItem.ToString() == "User Management")
            {
                // Load UserManagement form/user control
                UserManagement um = new UserManagement();
                um.TopLevel = false;
                um.FormBorderStyle = FormBorderStyle.None;
                um.Dock = DockStyle.Fill;
                panel1.Controls.Add(um);
                um.Show();
            }
            else if (comboRole.SelectedItem.ToString() == "Product Management")
            {
                // Load ProductManagement form/user control
                ProductManagement pm = new ProductManagement(username);
                pm.TopLevel = false;
                pm.FormBorderStyle = FormBorderStyle.None;
                pm.Dock = DockStyle.Fill;
                panel1.Controls.Add(pm);
                pm.Show();
            }
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            Login l = new Login();
            l.Show();
            this.Hide();
        }
    }
}
