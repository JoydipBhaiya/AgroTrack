using System;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class AddProduct : Form
    {
        string farmerusername;
        bool isAdmin = false;

        public AddProduct(string farmerusername)
        {
            InitializeComponent();
            this.farmerusername = farmerusername;
            isAdmin = (farmerusername.ToLower() == "admin"); // Adjust this check as needed
        }

        private void AddProduct_Load(object sender, EventArgs e)
        {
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
                            {
                                comboFarmer.Items.Add(reader["Username"].ToString());
                            }
                        }
                    }
                    if (comboFarmer.Items.Count > 0)
                        comboFarmer.SelectedIndex = 0;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to load farmers: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                comboFarmer.Visible = false;
                lblFarmer.Visible = false; 
            }
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            // Input validation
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

            string selectedFarmer = isAdmin ? comboFarmer.SelectedItem?.ToString() : farmerusername;
            if (string.IsNullOrWhiteSpace(selectedFarmer))
            {
                MessageBox.Show("No farmer selected.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string sql = @"INSERT INTO Product
                        (Name, Category, Description, Price, Quantity, ProductImage, FarmerUsername)
                        VALUES (@Name, @Category, @Description, @Price, @Quantity, @ProductImage, @FarmerUsername)";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Name", txtName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Category", txtCategory.Text.Trim());
                        cmd.Parameters.AddWithValue("@Description", txtDescription.Text.Trim());
                        cmd.Parameters.AddWithValue("@Price", price);
                        cmd.Parameters.AddWithValue("@Quantity", quantity);
                        cmd.Parameters.AddWithValue("@FarmerUsername", selectedFarmer);

                        // Handle image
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

                        int rows = cmd.ExecuteNonQuery();
                        if (rows > 0)
                        {
                            MessageBox.Show("Product added successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            txtName.Clear();
                            txtCategory.Clear();
                            txtDescription.Clear();
                            txtPrice.Clear();
                            txtQuantity.Clear();
                            picProduct.Image = null;
                            if (isAdmin && comboFarmer.Items.Count > 0)
                                comboFarmer.SelectedIndex = 0;
                            this.Close();
                        }
                        else
                        {
                            MessageBox.Show("Failed to add product.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnUploadPic_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                picProduct.Image = Image.FromFile(ofd.FileName);
            }
        }
    }
}
