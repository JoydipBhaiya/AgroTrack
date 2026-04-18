using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class ProductManagement : Form
    {
        string username;
        bool isAdmin = false;

        public ProductManagement(string username)
        {
            InitializeComponent();
            this.username = username;
            isAdmin = username.ToLower() == "admin"; // Adjust if your admin username is different
        }

        private void ProductManagement_Load(object sender, EventArgs e)
        {
            LoadProducts();
        }

        private void LoadProducts(string productNameFilter = "")
        {
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT Id, Name, Category, Description, Price, Quantity, ProductImage, FarmerUsername FROM Product WHERE 1=1";

                    if (!isAdmin)
                    {
                        query += " AND FarmerUsername = @FarmerUsername";
                    }

                    if (!string.IsNullOrWhiteSpace(productNameFilter))
                    {
                        query += " AND Name LIKE @ProductName";
                    }

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        if (!isAdmin)
                            cmd.Parameters.AddWithValue("@FarmerUsername", username);
                        if (!string.IsNullOrWhiteSpace(productNameFilter))
                            cmd.Parameters.AddWithValue("@ProductName", "%" + productNameFilter + "%");

                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);

                            dataGridView1.DataSource = dt;
                            dataGridView1.ReadOnly = true;
                            dataGridView1.AllowUserToAddRows = false;
                            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
                            dataGridView1.RowTemplate.Height = 80;

                            // Set column headers (optional)
                            dataGridView1.Columns["Id"].HeaderText = "Product ID";
                            dataGridView1.Columns["Name"].HeaderText = "Product Name";
                            dataGridView1.Columns["Category"].HeaderText = "Category";
                            dataGridView1.Columns["Description"].HeaderText = "Description";
                            dataGridView1.Columns["Price"].HeaderText = "Price";
                            dataGridView1.Columns["Quantity"].HeaderText = "Quantity";
                            dataGridView1.Columns["FarmerUsername"].HeaderText = "Farmer";

                            // Image column
                            if (dataGridView1.Columns["ProductImage"] != null)
                            {
                                DataGridViewImageColumn imgCol = (DataGridViewImageColumn)dataGridView1.Columns["ProductImage"];
                                imgCol.ImageLayout = DataGridViewImageCellLayout.Zoom;
                                imgCol.HeaderText = "Image";
                            }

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
            LoadProducts(txtProductName.Text.Trim());
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            AddProduct ap = new AddProduct(username);
            ap.ShowDialog();
            LoadProducts(txtProductName.Text.Trim()); 
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            // Delete the selected product
            if (dataGridView1.SelectedRows.Count > 0)
            {
                int productId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["Id"].Value);

                var result = MessageBox.Show("Are you sure you want to delete this product?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (result == DialogResult.Yes)
                {
                    try
                    {
                        using (SqlConnection conn = DBConn.GetConnection())
                        {
                            conn.Open();
                            string sql = "DELETE FROM Product WHERE Id=@Id";
                            using (SqlCommand cmd = new SqlCommand(sql, conn))
                            {
                                cmd.Parameters.AddWithValue("@Id", productId);
                                int rows = cmd.ExecuteNonQuery();
                                if (rows > 0)
                                {
                                    MessageBox.Show("Product deleted successfully!", "Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                    LoadProducts(txtProductName.Text.Trim());
                                }
                                else
                                {
                                    MessageBox.Show("Product not found or could not be deleted.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Failed to delete product: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Please select a product to delete.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnView_Click(object sender, EventArgs e)
        {
            // Ensure a row is selected
            if (dataGridView1.SelectedRows.Count > 0)
            {
                int productId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["Id"].Value);
                // Pass username and productId to ViewProduct form
                ViewProduct vp = new ViewProduct(username, productId);
                vp.ShowDialog();
                LoadProducts(txtProductName.Text.Trim()); // Optionally refresh after viewing/editing
            }
            else
            {
                MessageBox.Show("Please select a product to view or edit.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

    }
}
