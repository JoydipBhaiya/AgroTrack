using System;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class CustomerDashboard : Form
    {
        string username;
        public CustomerDashboard(string username)
        {
            InitializeComponent();
            this.username = username;
            lblUsername.Text = username;
            lblDate.Text = DateTime.Now.ToString("dd/MM/yyyy");

            // Setup ComboBox options if not set in Designer
            comboRole.Items.Clear();
            comboRole.Items.AddRange(new string[] { "Select Menu", "Market", "Cart", "Purchased History", "Profile" });
            comboRole.SelectedIndex = 0;
        }

        private void comboRole_SelectedIndexChanged(object sender, EventArgs e)
        {
            panel1.Controls.Clear();
            Form frm = null;

            switch (comboRole.SelectedItem.ToString())
            {
                case "Market":
                    frm = new Market(username);
                    break;
                case "Cart":
                    frm = new CustomerCart(username);
                    break;
                case "Purchased History":
                    frm = new CustPuchsHistory(username);
                    break;
                case "Profile":
                    frm = new Profile(username);
                    break;
            }
            if (frm != null)
            {
                frm.TopLevel = false;
                frm.FormBorderStyle = FormBorderStyle.None;
                frm.Dock = DockStyle.Fill;
                panel1.Controls.Add(frm);
                frm.Show();
            }
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            Login login = new Login();
            login.Show();
            this.Hide();
        }

        private void CustomerDashboard_Load_1(object sender, EventArgs e)
        {
            comboRole.SelectedIndex = 0; 
        }

    }
}
