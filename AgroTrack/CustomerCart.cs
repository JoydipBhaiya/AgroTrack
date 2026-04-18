using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class CustomerCart : Form
    {
        string customerUsername;

        public CustomerCart(string customerUsername)
        {
            InitializeComponent();
            this.customerUsername = customerUsername;
        }

        private void CustomerCart_Load_1(object sender, EventArgs e)
        {
            LoadCart();
        }

        private void LoadCart()
        {
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string query = @"SELECT C.Id, C.VendorInventoryId, V.ProductName, V.Category, V.ProductImage, 
                                            C.Quantity, C.Price, (C.Quantity * C.Price) AS Total
                                     FROM CustomerCart C
                                     JOIN VendorInventory V ON C.VendorInventoryId = V.Id
                                     WHERE C.CustomerUsername = @CustomerUsername";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CustomerUsername", customerUsername);

                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);
                            dataGridView1.DataSource = dt;
                            dataGridView1.ReadOnly = true;
                            dataGridView1.AllowUserToAddRows = false;
                            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
                            dataGridView1.RowTemplate.Height = 80;

                            // Set up image column
                            if (dataGridView1.Columns["ProductImage"] != null)
                            {
                                DataGridViewImageColumn imgCol = (DataGridViewImageColumn)dataGridView1.Columns["ProductImage"];
                                imgCol.ImageLayout = DataGridViewImageCellLayout.Zoom;
                                imgCol.HeaderText = "Image";
                            }

                            // Set headers
                            dataGridView1.Columns["ProductName"].HeaderText = "Product Name";
                            dataGridView1.Columns["Category"].HeaderText = "Category";
                            dataGridView1.Columns["Quantity"].HeaderText = "Quantity";
                            dataGridView1.Columns["Price"].HeaderText = "Price per Unit";
                            dataGridView1.Columns["Total"].HeaderText = "Total";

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
                UpdateTotal();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load cart: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnIncrease_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                int cartId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["Id"].Value);
                int vendorInventoryId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["VendorInventoryId"].Value);

                // Check stock from VendorInventory
                int availableStock = GetAvailableStock(vendorInventoryId);
                int currentQuantity = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["Quantity"].Value);

                if (currentQuantity + 1 > availableStock)
                {
                    MessageBox.Show("No more stock available.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                UpdateCartQuantity(cartId, currentQuantity + 1);
            }
            else
            {
                MessageBox.Show("Please select a cart item.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnDecrease_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                int cartId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["Id"].Value);
                int currentQuantity = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["Quantity"].Value);

                if (currentQuantity <= 1)
                {
                    // Optional: Remove item from cart if quantity drops to 0 or 1
                    RemoveFromCart(cartId);
                    return;
                }
                UpdateCartQuantity(cartId, currentQuantity - 1);
            }
            else
            {
                MessageBox.Show("Please select a cart item.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void UpdateCartQuantity(int cartId, int newQuantity)
        {
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string sql = "UPDATE CustomerCart SET Quantity=@Quantity WHERE Id=@Id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Quantity", newQuantity);
                        cmd.Parameters.AddWithValue("@Id", cartId);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadCart();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to update quantity: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RemoveFromCart(int cartId)
        {
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string sql = "DELETE FROM CustomerCart WHERE Id=@Id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", cartId);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadCart();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to remove item: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private int GetAvailableStock(int vendorInventoryId)
        {
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT Quantity FROM VendorInventory WHERE Id=@Id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", vendorInventoryId);
                        object val = cmd.ExecuteScalar();
                        if (val != null && val != DBNull.Value)
                            return Convert.ToInt32(val);
                    }
                }
            }
            catch { }
            return 0;
        }

        private void UpdateTotal()
        {
            decimal total = 0;
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.Cells["Total"].Value != DBNull.Value)
                    total += Convert.ToDecimal(row.Cells["Total"].Value);
            }
            txtTotal.Text = total.ToString("0.00");
        }

        private void dataGridView1_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            UpdateTotal();
        }


        private void btnPay_Click(object sender, EventArgs e)
        {
            CustomerPayment cp = new CustomerPayment(customerUsername);
            cp.ShowDialog();
            LoadCart(); 
        }

    }
}
