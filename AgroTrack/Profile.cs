using System;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class Profile : Form
    {
        string Username;
        string Role = "";

        public Profile(string username)
        {
            InitializeComponent();
            Username = username;
        }

        private void Profile_Load(object sender, EventArgs e)
        {
            // Make all fields readonly initially
            SetEditable(false);
            btnSave.Text = "Edit";
            btnUploadPic.Visible = false;

            // Hide vendor fields by default
            lblShopName.Visible = false;
            txtShopName.Visible = false;
            lblTradeLicense.Visible = false;
            txtTradeLicense.Visible = false;

            // Load user data
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT Name, Username, Password, Mobile, NID, Address, Age, Role, ShopName, TradeLicense, ProfileImage FROM UserTable WHERE Username=@Username AND deleted=0";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", Username);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                txtName.Text = reader["Name"].ToString();
                                txtUsername.Text = reader["Username"].ToString();
                                txtPassword.Text = reader["Password"].ToString();
                                txtMobile.Text = reader["Mobile"].ToString();
                                txtNid.Text = reader["NID"].ToString();
                                txtAddress.Text = reader["Address"].ToString();
                                txtAge.Text = reader["Age"].ToString();
                                Role = reader["Role"].ToString();
                                txtShopName.Text = reader["ShopName"].ToString();
                                txtTradeLicense.Text = reader["TradeLicense"].ToString();

                                // Show/hide vendor fields based on role
                                if (Role == "Vendor")
                                {
                                    lblShopName.Visible = true;
                                    txtShopName.Visible = true;
                                    lblTradeLicense.Visible = true;
                                    txtTradeLicense.Visible = true;
                                }
                                else
                                {
                                    lblShopName.Visible = false;
                                    txtShopName.Visible = false;
                                    lblTradeLicense.Visible = false;
                                    txtTradeLicense.Visible = false;
                                }

                                // Handle profile picture
                                if (reader["ProfileImage"] != DBNull.Value)
                                {
                                    byte[] imgBytes = (byte[])reader["ProfileImage"];
                                    if (imgBytes.Length > 0)
                                    {
                                        using (MemoryStream ms = new MemoryStream(imgBytes))
                                        {
                                            picProfile.Image = Image.FromStream(ms);
                                        }
                                    }
                                    else
                                    {
                                        picProfile.Image = null;
                                    }
                                }
                                else
                                {
                                    picProfile.Image = null;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load profile: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SetEditable(bool editable)
        {
            txtName.ReadOnly = !editable;
            txtUsername.ReadOnly = true;
            txtPassword.ReadOnly = !editable;
            txtMobile.ReadOnly = !editable;
            txtNid.ReadOnly = !editable;
            txtAddress.ReadOnly = !editable;
            txtAge.ReadOnly = !editable;

            // Vendor fields: editable only if role is Vendor and in edit mode, hidden otherwise
            if (Role == "Vendor")
            {
                txtShopName.ReadOnly = !editable ? true : false;
                txtTradeLicense.ReadOnly = !editable ? true : false;
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (btnSave.Text == "Edit")
            {
                btnSave.Text = "Save";
                SetEditable(true);
                btnUploadPic.Visible = true;
            }
            else
            {
                // Save textual data only (not image)
                try
                {
                    using (SqlConnection conn = DBConn.GetConnection())
                    {
                        conn.Open();
                        string sql = (Role == "Vendor")
                            ? "UPDATE UserTable SET Name=@Name, Password=@Password, Mobile=@Mobile, NID=@NID, Address=@Address, Age=@Age, ShopName=@ShopName, TradeLicense=@TradeLicense WHERE Username=@Username"
                            : "UPDATE UserTable SET Name=@Name, Password=@Password, Mobile=@Mobile, NID=@NID, Address=@Address, Age=@Age WHERE Username=@Username";

                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@Name", txtName.Text.Trim());
                            cmd.Parameters.AddWithValue("@Password", txtPassword.Text);
                            cmd.Parameters.AddWithValue("@Mobile", txtMobile.Text.Trim());
                            cmd.Parameters.AddWithValue("@NID", txtNid.Text.Trim());
                            cmd.Parameters.AddWithValue("@Address", txtAddress.Text.Trim());
                            cmd.Parameters.AddWithValue("@Age", txtAge.Text.Trim());
                            cmd.Parameters.AddWithValue("@Username", Username);

                            if (Role == "Vendor")
                            {
                                cmd.Parameters.AddWithValue("@ShopName", txtShopName.Text.Trim());
                                cmd.Parameters.AddWithValue("@TradeLicense", txtTradeLicense.Text.Trim());
                            }

                            int rows = cmd.ExecuteNonQuery();
                            if (rows > 0)
                                MessageBox.Show("Profile updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            else
                                MessageBox.Show("No changes saved.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to update profile: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }

                btnSave.Text = "Edit";
                SetEditable(false);
                btnUploadPic.Visible = false;
            }
        }

        private void btnUploadPic_Click(object sender, EventArgs e)
        {
            // Save image instantly when changed
            if (btnSave.Text == "Save")
            {
                OpenFileDialog ofd = new OpenFileDialog();
                ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    picProfile.Image = Image.FromFile(ofd.FileName);

                    // Save the image to the database immediately
                    try
                    {
                        using (SqlConnection conn = DBConn.GetConnection())
                        {
                            conn.Open();
                            string sql = "UPDATE UserTable SET ProfileImage=@ProfileImage WHERE Username=@Username";
                            using (SqlCommand cmd = new SqlCommand(sql, conn))
                            {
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
                                cmd.Parameters.AddWithValue("@Username", Username);

                                int rows = cmd.ExecuteNonQuery();
                                if (rows > 0)
                                    MessageBox.Show("Profile picture updated.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                else
                                    MessageBox.Show("Failed to update picture.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Failed to update picture: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }
    }
}
