using System;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class ViewProduct : Form
    {
        string currentUsername;
        bool isAdmin = false;
        int productId;

        // Constructor for admin/farmer, pass username and productId to view/edit
        public ViewProduct(string username, int productId)
        {
            InitializeComponent();
            this.currentUsername = username;
            this.productId = productId;
            isAdmin = (username.ToLower() == "admin"); // Adjust as per your logic
        }

        private void ViewProduct_Load(object sender, EventArgs e)
        {
            btnSave.Text = "Edit";
            SetEditable(false);
            btnChangePic.Visible = false;

            if (isAdmin)
            {
                comboFarmer.Visible = true;
                comboFarmer.Items.Clear();
                try
                {
                    using (SqlConnection conn = DBConn.GetConnection())
                    {
                        conn.Open();
                        string sql = "SELECT Username FROM UserTable WHERE Role='Farmer' AND deleted=0";
                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                                comboFarmer.Items.Add(reader["Username"].ToString());
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to load farmers: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                comboFarmer.Visible = false;
                lblFarmer.Visible= false;
            }

            // Load product info
            LoadProductInfo();
        }

        private void LoadProductInfo()
        {
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT Name, Category, Description, Price, Quantity, ProductImage, FarmerUsername FROM Product WHERE Id=@Id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", productId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                txtName.Text = reader["Name"].ToString();
                                txtCategory.Text = reader["Category"].ToString();
                                txtDescription.Text = reader["Description"].ToString();
                                txtPrice.Text = reader["Price"].ToString();
                                txtQuantity.Text = reader["Quantity"].ToString();

                                if (isAdmin)
                                {
                                    string farmer = reader["FarmerUsername"].ToString();
                                    int idx = comboFarmer.Items.IndexOf(farmer);
                                    comboFarmer.SelectedIndex = idx >= 0 ? idx : -1;
                                }

                                // Product image
                                if (reader["ProductImage"] != DBNull.Value)
                                {
                                    byte[] imgBytes = (byte[])reader["ProductImage"];
                                    if (imgBytes.Length > 0)
                                    {
                                        using (MemoryStream ms = new MemoryStream(imgBytes))
                                            picProduct.Image = Image.FromStream(ms);
                                    }
                                    else
                                    {
                                        picProduct.Image = null;
                                    }
                                }
                                else
                                {
                                    picProduct.Image = null;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load product: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SetEditable(bool editable)
        {
            txtName.ReadOnly = !editable;
            txtCategory.ReadOnly = !editable;
            txtDescription.ReadOnly = !editable;
            txtPrice.ReadOnly = !editable;
            txtQuantity.ReadOnly = !editable;
            comboFarmer.Enabled = (isAdmin && editable);
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (btnSave.Text == "Edit")
            {
                btnSave.Text = "Save";
                SetEditable(true);
                btnChangePic.Visible = true;
            }
            else // Save
            {
                // Validate input
                if (string.IsNullOrWhiteSpace(txtName.Text) ||
                    string.IsNullOrWhiteSpace(txtCategory.Text) ||
                    string.IsNullOrWhiteSpace(txtDescription.Text) ||
                    string.IsNullOrWhiteSpace(txtPrice.Text) ||
                    string.IsNullOrWhiteSpace(txtQuantity.Text))
                {
                    MessageBox.Show("Please fill all fields.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                decimal price;
                int quantity;
                if (!decimal.TryParse(txtPrice.Text, out price) || price < 0)
                {
                    MessageBox.Show("Enter a valid price.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (!int.TryParse(txtQuantity.Text, out quantity) || quantity < 0)
                {
                    MessageBox.Show("Enter a valid quantity.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string farmer = isAdmin ? comboFarmer.SelectedItem?.ToString() : currentUsername;
                if (isAdmin && string.IsNullOrWhiteSpace(farmer))
                {
                    MessageBox.Show("No farmer selected.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                try
                {
                    using (SqlConnection conn = DBConn.GetConnection())
                    {
                        conn.Open();
                        string sql = @"UPDATE Product
                                SET Name=@Name, Category=@Category, Description=@Description, 
                                    Price=@Price, Quantity=@Quantity, FarmerUsername=@FarmerUsername
                                WHERE Id=@Id";
                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@Name", txtName.Text.Trim());
                            cmd.Parameters.AddWithValue("@Category", txtCategory.Text.Trim());
                            cmd.Parameters.AddWithValue("@Description", txtDescription.Text.Trim());
                            cmd.Parameters.AddWithValue("@Price", price);
                            cmd.Parameters.AddWithValue("@Quantity", quantity);
                            cmd.Parameters.AddWithValue("@FarmerUsername", farmer);
                            cmd.Parameters.AddWithValue("@Id", productId);

                            int rows = cmd.ExecuteNonQuery();
                            if (rows > 0)
                                MessageBox.Show("Product updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            else
                                MessageBox.Show("No changes saved.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to update product: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }

                btnSave.Text = "Edit";
                SetEditable(false);
                btnChangePic.Visible = false;
            }
        }

        private void btnChangePic_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                picProduct.Image = Image.FromFile(ofd.FileName);

                // Save image instantly when changed
                try
                {
                    using (SqlConnection conn = DBConn.GetConnection())
                    {
                        conn.Open();
                        string sql = "UPDATE Product SET ProductImage=@ProductImage WHERE Id=@Id";
                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            if (picProduct.Image != null)
                            {
                                using (MemoryStream ms = new MemoryStream())
                                {
                                    picProduct.Image.Save(ms, picProduct.Image.RawFormat);
                                    cmd.Parameters.AddWithValue("@ProductImage", ms.ToArray());
                                }
                            }
                            else
                            {
                                cmd.Parameters.AddWithValue("@ProductImage", DBNull.Value);
                            }
                            cmd.Parameters.AddWithValue("@Id", productId);

                            int rows = cmd.ExecuteNonQuery();
                            if (rows > 0)
                                MessageBox.Show("Product image updated.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            else
                                MessageBox.Show("Failed to update image.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to update image: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void label2_Click(object sender, EventArgs e)
        {

        }
    }
}
