using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class VendorInventory : Form
    {
        string vendorUsername;

        public VendorInventory(string vendorUsername)
        {
            InitializeComponent();
            this.vendorUsername = vendorUsername;
        }

        private void VendorInventory_Load(object sender, EventArgs e)
        {
            LoadInventory();
        }

        private void LoadInventory(string nameFilter = "")
        {
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string query = @"SELECT Id, ProductID, ProductName, Category, Description, ProductImage, FarmerUsername, Quantity, Price
                                     FROM VendorInventory
                                     WHERE VendorUsername=@VendorUsername";
                    if (!string.IsNullOrWhiteSpace(nameFilter))
                        query += " AND ProductName LIKE @NameFilter";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@VendorUsername", vendorUsername);
                        if (!string.IsNullOrWhiteSpace(nameFilter))
                            cmd.Parameters.AddWithValue("@NameFilter", "%" + nameFilter + "%");

                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);
                            dataGridView1.DataSource = dt;
                            dataGridView1.ReadOnly = true;
                            dataGridView1.AllowUserToAddRows = false;
                            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
                            dataGridView1.RowTemplate.Height = 80;

                            // Set up image column if exists
                            if (dataGridView1.Columns["ProductImage"] != null)
                            {
                                DataGridViewImageColumn imgCol = (DataGridViewImageColumn)dataGridView1.Columns["ProductImage"];
                                imgCol.ImageLayout = DataGridViewImageCellLayout.Zoom;
                                imgCol.HeaderText = "Image";
                            }

                            // Set headers
                            dataGridView1.Columns["ProductName"].HeaderText = "Product Name";
                            dataGridView1.Columns["Category"].HeaderText = "Category";
                            dataGridView1.Columns["Description"].HeaderText = "Description";
                            dataGridView1.Columns["Quantity"].HeaderText = "Stock";
                            dataGridView1.Columns["FarmerUsername"].HeaderText = "Farmer";
                            dataGridView1.Columns["Price"].HeaderText = "Price";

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
                MessageBox.Show("Failed to load inventory: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            LoadInventory(textBox1.Text.Trim());
        }

        private void btnAddPrice_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                decimal price;
                if (!decimal.TryParse(txtPrice.Text, out price) || price <= 0)
                {
                    MessageBox.Show("Enter a valid price greater than 0.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int invId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["Id"].Value);
                try
                {
                    using (SqlConnection conn = DBConn.GetConnection())
                    {
                        conn.Open();
                        string sql = "UPDATE VendorInventory SET Price=@Price WHERE Id=@Id";
                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@Price", price);
                            cmd.Parameters.AddWithValue("@Id", invId);
                            int rows = cmd.ExecuteNonQuery();
                            if (rows > 0)
                            {
                                MessageBox.Show("Price updated.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                txtPrice.Text = string.Empty;
                                LoadInventory(textBox1.Text.Trim());
                            }
                            else
                            {
                                MessageBox.Show("Failed to update price.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Database error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                MessageBox.Show("Please select a product from the list.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
