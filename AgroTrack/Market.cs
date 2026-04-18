using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class Market : Form
    {
        string customerUsername;
        public Market(string customerUsername)
        {
            InitializeComponent();
            this.customerUsername = customerUsername;
        }

        private void Market_Load(object sender, EventArgs e)
        {
            LoadVendors();
            LoadProducts();
        }

        private void LoadVendors()
        {
            try
            {
                comboVendor.Items.Clear();
                comboVendor.Items.Add("Select Shop");

                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT DISTINCT ShopName FROM UserTable WHERE Role='Vendor' AND ShopName IS NOT NULL AND ShopName <> ''";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                comboVendor.Items.Add(reader["ShopName"].ToString());
                            }
                        }
                    }
                }
                comboVendor.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load vendors: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadProducts(string nameFilter = "", string vendorShop = "")
        {
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    // Join VendorInventory and UserTable to get ShopName for filtering
                    string query = @"SELECT V.Id, V.ProductName, V.Category, V.Description, V.ProductImage, V.Quantity, V.Price, U.ShopName, V.VendorUsername
                                     FROM VendorInventory V
                                     JOIN UserTable U ON V.VendorUsername = U.Username
                                     WHERE V.Price IS NOT NULL AND V.Price > 0";

                    if (!string.IsNullOrWhiteSpace(nameFilter))
                        query += " AND V.ProductName LIKE @ProductName";

                    if (!string.IsNullOrWhiteSpace(vendorShop) && vendorShop != "Select Shop")
                        query += " AND U.ShopName = @ShopName";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        if (!string.IsNullOrWhiteSpace(nameFilter))
                            cmd.Parameters.AddWithValue("@ProductName", "%" + nameFilter + "%");
                        if (!string.IsNullOrWhiteSpace(vendorShop) && vendorShop != "Select Shop")
                            cmd.Parameters.AddWithValue("@ShopName", vendorShop);

                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);
                            dataGridView1.DataSource = dt;
                            dataGridView1.ReadOnly = true;
                            dataGridView1.AllowUserToAddRows = false;
                            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
                            dataGridView1.RowTemplate.Height = 80;

                            // Set image column if present
                            if (dataGridView1.Columns["ProductImage"] != null)
                            {
                                DataGridViewImageColumn imgCol = (DataGridViewImageColumn)dataGridView1.Columns["ProductImage"];
                                imgCol.ImageLayout = DataGridViewImageCellLayout.Zoom;
                                imgCol.HeaderText = "Image";
                            }

                            dataGridView1.Columns["ProductName"].HeaderText = "Product Name";
                            dataGridView1.Columns["Category"].HeaderText = "Category";
                            dataGridView1.Columns["Description"].HeaderText = "Description";
                            dataGridView1.Columns["Quantity"].HeaderText = "Stock";
                            dataGridView1.Columns["Price"].HeaderText = "Price";
                            dataGridView1.Columns["ShopName"].HeaderText = "Shop Name";
                            dataGridView1.Columns["VendorUsername"].HeaderText = "Vendor";

                            // Convert byte[] to Image for display
                            foreach (DataGridViewRow dgvr in dataGridView1.Rows)
                            {
                                if (dgvr.Cells["ProductImage"].Value != DBNull.Value && dgvr.Cells["ProductImage"].Value != null)
                                {
                                    byte[] imgBytes = dgvr.Cells["ProductImage"].Value as byte[];
                                    if (imgBytes != null && imgBytes.Length > 0)
                                    {
                                        using (MemoryStream ms = new MemoryStream(imgBytes))
                                        {
                                            dgvr.Cells["ProductImage"].Value = Image.FromStream(ms);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load products: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void txtProductName_TextChanged(object sender, EventArgs e)
        {
            string vendorShop = comboVendor.SelectedItem?.ToString() ?? "";
            LoadProducts(txtProductName.Text.Trim(), vendorShop);
        }

        private void comboVendor_SelectedIndexChanged(object sender, EventArgs e)
        {
            string vendorShop = comboVendor.SelectedItem?.ToString() ?? "";
            LoadProducts(txtProductName.Text.Trim(), vendorShop);
        }

        private void btnAddToCart_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                int invId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["Id"].Value);
                string vendorUsername = dataGridView1.SelectedRows[0].Cells["VendorUsername"].Value.ToString();
                int quantity = 1; // Default 1 for add to cart, you can use a NumericUpDown for custom quantity
                decimal price = Convert.ToDecimal(dataGridView1.SelectedRows[0].Cells["Price"].Value);

                // SQL for CustomerCart: (Id, CustomerUsername, VendorInventoryId, VendorUsername, Quantity, Price)
                try
                {
                    using (SqlConnection conn = DBConn.GetConnection())
                    {
                        conn.Open();

                        // Optional: Check if already in cart, increase quantity if yes
                        string checkSql = @"SELECT COUNT(*) FROM CustomerCart WHERE CustomerUsername=@CustomerUsername AND VendorInventoryId=@VendorInventoryId";
                        using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                        {
                            checkCmd.Parameters.AddWithValue("@CustomerUsername", customerUsername);
                            checkCmd.Parameters.AddWithValue("@VendorInventoryId", invId);

                            int count = (int)checkCmd.ExecuteScalar();
                            if (count > 0)
                            {
                                // If already in cart, increase quantity
                                string updateSql = @"UPDATE CustomerCart SET Quantity = Quantity + @Quantity WHERE CustomerUsername=@CustomerUsername AND VendorInventoryId=@VendorInventoryId";
                                using (SqlCommand updateCmd = new SqlCommand(updateSql, conn))
                                {
                                    updateCmd.Parameters.AddWithValue("@Quantity", quantity);
                                    updateCmd.Parameters.AddWithValue("@CustomerUsername", customerUsername);
                                    updateCmd.Parameters.AddWithValue("@VendorInventoryId", invId);
                                    updateCmd.ExecuteNonQuery();
                                }
                            }
                            else
                            {
                                // Else, insert new row
                                string insertSql = @"INSERT INTO CustomerCart (CustomerUsername, VendorInventoryId, VendorUsername, Quantity, Price)
                                                     VALUES (@CustomerUsername, @VendorInventoryId, @VendorUsername, @Quantity, @Price)";
                                using (SqlCommand insertCmd = new SqlCommand(insertSql, conn))
                                {
                                    insertCmd.Parameters.AddWithValue("@CustomerUsername", customerUsername);
                                    insertCmd.Parameters.AddWithValue("@VendorInventoryId", invId);
                                    insertCmd.Parameters.AddWithValue("@VendorUsername", vendorUsername);
                                    insertCmd.Parameters.AddWithValue("@Quantity", quantity);
                                    insertCmd.Parameters.AddWithValue("@Price", price);
                                    insertCmd.ExecuteNonQuery();
                                }
                            }
                        }
                        MessageBox.Show("Added to cart.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to add to cart: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                MessageBox.Show("Please select a product to add to cart.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
