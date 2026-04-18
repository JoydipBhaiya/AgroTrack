using System;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class Registration : Form
    {
        private bool showPassword = false;

        public Registration()
        {
            InitializeComponent();
            btnShowHide.Text = "Show";
            txtPassword.UseSystemPasswordChar = true;
            txtConPass.UseSystemPasswordChar = true;
        }

        private void Registration_Load(object sender, EventArgs e)
        {
            comboRole.Items.Clear();
            comboRole.Items.AddRange(new string[] { "Farmer", "Vendor", "Customer" });
            comboRole.SelectedIndex = 0;
            SetVendorFields(false);
        }

        private void comboRole_SelectedIndexChanged(object sender, EventArgs e)
        {
            SetVendorFields(comboRole.SelectedItem.ToString() == "Vendor");
        }

        private void SetVendorFields(bool enabled)
        {
            txtShopName.ReadOnly = !enabled;
            txtTradeLicense.ReadOnly = !enabled;
            if (!enabled)
            {
                txtShopName.Clear();
                txtTradeLicense.Clear();
            }
        }

        private void btnShowHide_Click(object sender, EventArgs e)
        {
            showPassword = !showPassword;
            txtPassword.UseSystemPasswordChar = !showPassword;
            txtConPass.UseSystemPasswordChar = !showPassword;
            btnShowHide.Text = showPassword ? "Hide" : "Show";
        }

        private void btnUploadPic_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                picProfile.Image = Image.FromFile(ofd.FileName);
            }
        }

        private void lblLogin_Click(object sender, EventArgs e)
        {
            Login l = new Login();
            l.Show();
            this.Hide();
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            // Registration button logic
            if (!ValidateFields())
                return;

            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();

                    // 1. Check for duplicate username
                    string checkUserSql = "SELECT COUNT(*) FROM UserTable WHERE Username=@Username";
                    using (SqlCommand checkCmd = new SqlCommand(checkUserSql, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@Username", txtUsername.Text.Trim());
                        int count = (int)checkCmd.ExecuteScalar();
                        if (count > 0)
                        {
                            MessageBox.Show("Username is already taken. Please choose a different username.", "Duplicate Username", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    // 2. Proceed with registration
                    string sql = @"INSERT INTO UserTable
                (Name, Username, Password, Mobile, NID, Address, Age, Role, ShopName, TradeLicense, ProfileImage, deleted)
                VALUES (@Name, @Username, @Password, @Mobile, @NID, @Address, @Age, @Role, @ShopName, @TradeLicense, @ProfileImage, 0)";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", txtName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Username", txtUsername.Text.Trim());
                        cmd.Parameters.AddWithValue("@Password", txtPassword.Text);
                        cmd.Parameters.AddWithValue("@Mobile", txtMobile.Text.Trim());
                        cmd.Parameters.AddWithValue("@NID", txtNid.Text.Trim());
                        cmd.Parameters.AddWithValue("@Address", txtAddress.Text.Trim());
                        cmd.Parameters.AddWithValue("@Age", int.Parse(txtAge.Text.Trim()));
                        cmd.Parameters.AddWithValue("@Role", comboRole.SelectedItem.ToString());
                        cmd.Parameters.AddWithValue("@ShopName", txtShopName.ReadOnly ? "" : txtShopName.Text.Trim());
                        cmd.Parameters.AddWithValue("@TradeLicense", txtTradeLicense.ReadOnly ? "" : txtTradeLicense.Text.Trim());

                        // Profile Image
                        if (picProfile.Image != null)
                        {
                            using (MemoryStream ms = new MemoryStream())
                            {
                                picProfile.Image.Save(ms, picProfile.Image.RawFormat);
                                cmd.Parameters.AddWithValue("@ProfileImage", ms.ToArray());
                            }
                        }
                        else
                        {
                            cmd.Parameters.AddWithValue("@ProfileImage", DBNull.Value);
                        }

                        int rows = cmd.ExecuteNonQuery();
                        if (rows > 0)
                        {
                            MessageBox.Show("Registration successful!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            ClearFields();
                            Login l = new Login();
                            l.Show();
                            this.Hide();
                        }
                        else
                        {
                            MessageBox.Show("Registration failed!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        private bool ValidateFields()
        {
            // Check required fields
            if (string.IsNullOrWhiteSpace(txtName.Text) ||
                string.IsNullOrWhiteSpace(txtUsername.Text) ||
                string.IsNullOrWhiteSpace(txtPassword.Text) ||
                string.IsNullOrWhiteSpace(txtConPass.Text) ||
                string.IsNullOrWhiteSpace(txtMobile.Text) ||
                string.IsNullOrWhiteSpace(txtNid.Text) ||
                string.IsNullOrWhiteSpace(txtAddress.Text) ||
                string.IsNullOrWhiteSpace(txtAge.Text))
            {
                MessageBox.Show("Please fill all required fields.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            // Password match
            if (txtPassword.Text != txtConPass.Text)
            {
                MessageBox.Show("Passwords do not match.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            // Mobile validation (11 digits)
            if (txtMobile.Text.Length != 11 || !txtMobile.Text.All(char.IsDigit))
            {
                MessageBox.Show("Mobile number must be exactly 11 digits.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            // NID validation (10 digits)
            if (txtNid.Text.Length != 10 || !txtNid.Text.All(char.IsDigit))
            {
                MessageBox.Show("NID must be exactly 10 digits.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            // Age validation
            int age;
            if (!int.TryParse(txtAge.Text.Trim(), out age) || age < 18 || age > 120)
            {
                MessageBox.Show("Enter a valid age (18-120).", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            // Vendor checks
            if (comboRole.SelectedItem.ToString() == "Vendor")
            {
                if (string.IsNullOrWhiteSpace(txtShopName.Text) ||
                    string.IsNullOrWhiteSpace(txtTradeLicense.Text))
                {
                    MessageBox.Show("Shop Name and Trade License required for vendors.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }
            return true;
        }

        private void ClearFields()
        {
            txtName.Clear();
            txtUsername.Clear();
            txtPassword.Clear();
            txtConPass.Clear();
            txtMobile.Clear();
            txtNid.Clear();
            txtAddress.Clear();
            txtAge.Clear();
            txtShopName.Clear();
            txtTradeLicense.Clear();
            comboRole.SelectedIndex = 0;
            picProfile.Image = null;
        }
    }
}
