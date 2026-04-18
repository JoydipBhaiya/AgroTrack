using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class ProductMarketplace : Form
    {
        string vendorUsername;

        public ProductMarketplace(string vendorUsername)
        {
            InitializeComponent();
            this.vendorUsername = vendorUsername;
            dataGridView1.SelectionChanged += dataGridView1_SelectionChanged;
            txtQuantity.KeyPress += txtQuantity_KeyPress;
        }

        private void ProductMarketplace_Load(object sender, EventArgs e)
        {
            LoadProducts();
            txtQuantity.Text = "1";
        }

        private void LoadProducts(string nameFilter = "")
        {
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT Id, Name, Category, Description, Price, Quantity, ProductImage, FarmerUsername FROM Product";
                    if (!string.IsNullOrWhiteSpace(nameFilter))
                    {
                        query += " WHERE Name LIKE @NameFilter";
                    }

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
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

                            dataGridView1.Columns["Id"].HeaderText = "Product ID";
                            dataGridView1.Columns["Name"].HeaderText = "Product Name";
                            dataGridView1.Columns["Category"].HeaderText = "Category";
                            dataGridView1.Columns["Description"].HeaderText = "Description";
                            dataGridView1.Columns["Price"].HeaderText = "Price";
                            dataGridView1.Columns["Quantity"].HeaderText = "Stock";
                            dataGridView1.Columns["FarmerUsername"].HeaderText = "Farmer";

                            // Set image column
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

        // Reset txtQuantity to 1 whenever row changes
        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            txtQuantity.Text = "1";
        }

        // Allow only numbers in txtQuantity
        private void txtQuantity_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void btnBUY_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                int productId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["Id"].Value);
                string farmerUsername = dataGridView1.SelectedRows[0].Cells["FarmerUsername"].Value.ToString();
                double price = Convert.ToDouble(dataGridView1.SelectedRows[0].Cells["Price"].Value);
                int stock = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["Quantity"].Value);

                int quantity;
                if (!int.TryParse(txtQuantity.Text.Trim(), out quantity) || quantity < 1)
                {
                    MessageBox.Show("Enter a valid positive quantity.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (quantity > stock)
                {
                    MessageBox.Show($"Only {stock} items available in stock.", "Stock Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                double totalAmount = price * quantity;

                // Open VendorPayment form and pass parameters
                VendorPayment paymentForm = new VendorPayment(vendorUsername, farmerUsername, totalAmount, productId, quantity);
                paymentForm.ShowDialog();
                LoadProducts();
                txtQuantity.Text = "1";
            }
            else
            {
                MessageBox.Show("Please select a product to buy.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}