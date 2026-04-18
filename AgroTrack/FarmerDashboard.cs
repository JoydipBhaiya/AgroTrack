using System;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class FarmerDashboard : Form
    {
        string username;
        public FarmerDashboard(string username)
        {
            InitializeComponent();
            this.username = username;
            lblUsername.Text = username;
            lblDate.Text = DateTime.Now.ToString("dd/MM/yyyy");
        }

        private void FarmerDashboard_Load_1(object sender, EventArgs e)
        {
            // Populate comboRole options
            comboRole.Items.Clear();
            comboRole.Items.AddRange(new string[] { "Select Menu", "Product Management", "Sales", "Profile" });
            comboRole.SelectedIndex = 0; // Default selection
        }

        private void comboRole_SelectedIndexChanged(object sender, EventArgs e)
        {
            panel1.Controls.Clear();

            Form formToShow = null;
            switch (comboRole.SelectedItem.ToString())
            {
                case "Product Management":
                    formToShow = new ProductManagement(username);
                    break;
                
                case "Sales":
                    formToShow = new FarmerSales(username); 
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
