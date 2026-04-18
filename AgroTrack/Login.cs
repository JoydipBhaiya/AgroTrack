using System;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class Login : Form
    {
        private bool showPassword = false;
        

        public Login()
        {
            InitializeComponent();
            btnShowHide.Text = "Show";
            txtPassword.UseSystemPasswordChar = true;
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            HomePage h = new HomePage();
            h.Show();
            this.Hide();
        }

        private void lblRegister_Click(object sender, EventArgs e)
        {
            Registration r = new Registration();
            r.Show();
            this.Hide();
        }

        private void btnShowHide_Click(object sender, EventArgs e)
        {
            showPassword = !showPassword;
            txtPassword.UseSystemPasswordChar = !showPassword;
            btnShowHide.Text = showPassword ? "Hide" : "Show";
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Please enter username and password.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // First, check admin login
            using (SqlConnection conn = DBConn.GetConnection())
            {
                conn.Open();

                string adminQuery = "SELECT COUNT(*) FROM AdminTable WHERE Username=@username AND Password=@password";
                using (SqlCommand adminCmd = new SqlCommand(adminQuery, conn))
                {
                    adminCmd.Parameters.AddWithValue("@username", username);
                    adminCmd.Parameters.AddWithValue("@password", password);

                    int adminCount = (int)adminCmd.ExecuteScalar();
                    if (adminCount > 0)
                    {
                        // Go to Admin Dashboard
                        AdminDashboard adminDashboard = new AdminDashboard(username);
                        adminDashboard.Show();
                        this.Hide();
                        return;
                    }
                }

                // Next, check regular users
                string userQuery = "SELECT Role FROM UserTable WHERE Username=@username AND Password=@password AND deleted=0";
                using (SqlCommand userCmd = new SqlCommand(userQuery, conn))
                {
                    userCmd.Parameters.AddWithValue("@username", username);
                    userCmd.Parameters.AddWithValue("@password", password);

                    object result = userCmd.ExecuteScalar();
                    if (result != null)
                    {
                        string role = result.ToString();
                        // Redirect to role-based dashboard
                        if (role == "Farmer")
                        {
                            FarmerDashboard f = new FarmerDashboard(username);
                            f.Show();
                        }
                        else if (role == "Vendor")
                        {
                            VendorDashboard v = new VendorDashboard(username);
                            v.Show();
                        }
                        else if (role == "Customer")
                        {
                            CustomerDashboard c = new CustomerDashboard(username);
                            c.Show();
                        }
                        this.Hide();
                        return;
                    }
                    else
                    {
                        MessageBox.Show("Invalid username or password.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }

            txtUsername.Text = null;
            txtPassword.Text = null;
        }
    }
}
