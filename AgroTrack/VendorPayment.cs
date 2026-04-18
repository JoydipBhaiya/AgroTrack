using System;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class VendorPayment : Form
    {
        string vendorUsername;
        string farmerUsername;
        double amount;
        int productId;
        int quantity;

        public VendorPayment(string vendorUsername, string farmerUsername, double amount, int productId, int quantity)
        {
            InitializeComponent();
            this.vendorUsername = vendorUsername;
            this.farmerUsername = farmerUsername;
            this.amount = amount;
            this.productId = productId;
            this.quantity = quantity;
            this.Load += VendorPayment_Load;
        }

        private void VendorPayment_Load(object sender, EventArgs e)
        {
            txtAmount.Text = amount.ToString("0.00");
            txtAmount.ReadOnly = true;
            comboMethod.Items.Clear();
            comboMethod.Items.AddRange(new string[] { "Bkash", "Nagad", "Card", "Rocket" });
            comboMethod.SelectedIndex = 0;
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtAcNumber.Text) || comboMethod.SelectedIndex < 0)
            {
                MessageBox.Show("Please fill all fields and select a payment method.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string acNumber = txtAcNumber.Text.Trim();
            string payMethod = comboMethod.SelectedItem.ToString();

            // Check if enough stock is available
            int stockAvailable = GetProductStock(productId);
            if (quantity > stockAvailable)
            {
                MessageBox.Show("Not enough stock available.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    SqlTransaction tran = conn.BeginTransaction();

                    try
                    {
                        // 1. Add to FarmerSales
                        string sql = @"INSERT INTO FarmerSales
                            (VendorUsername, AcNumber, Amount, FarmerUsername, PaymentMethod)
                            VALUES (@VendorUsername, @AcNumber, @Amount, @FarmerUsername, @PaymentMethod)";

                        using (SqlCommand cmd = new SqlCommand(sql, conn, tran))
                        {
                            cmd.Parameters.AddWithValue("@VendorUsername", vendorUsername);
                            cmd.Parameters.AddWithValue("@AcNumber", acNumber);
                            cmd.Parameters.AddWithValue("@Amount", amount);
                            cmd.Parameters.AddWithValue("@FarmerUsername", farmerUsername);
                            cmd.Parameters.AddWithValue("@PaymentMethod", payMethod);

                            int rows = cmd.ExecuteNonQuery();
                            if (rows <= 0)
                            {
                                tran.Rollback();
                                MessageBox.Show("Failed to add payment.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                return;
                            }
                        }

                        // 2. Update Product Quantity (decrement stock)
                        string updateSql = "UPDATE Product SET Quantity = Quantity - @Quantity WHERE Id = @Id";
                        using (SqlCommand updateCmd = new SqlCommand(updateSql, conn, tran))
                        {
                            updateCmd.Parameters.AddWithValue("@Quantity", quantity);
                            updateCmd.Parameters.AddWithValue("@Id", productId);
                            updateCmd.ExecuteNonQuery();
                        }

                        // 3. Get product info from Product table
                        string selectSql = @"SELECT Name, Category, Description, ProductImage, FarmerUsername FROM Product WHERE Id = @Id";
                        string productName = "", category = "", description = "", farmerUser = "";
                        byte[] productImage = null;

                        using (SqlCommand selectCmd = new SqlCommand(selectSql, conn, tran))
                        {
                            selectCmd.Parameters.AddWithValue("@Id", productId);
                            using (SqlDataReader reader = selectCmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    productName = reader["Name"].ToString();
                                    category = reader["Category"].ToString();
                                    description = reader["Description"].ToString();
                                    farmerUser = reader["FarmerUsername"].ToString();
                                    if (reader["ProductImage"] != DBNull.Value)
                                        productImage = (byte[])reader["ProductImage"];
                                }
                            }
                        }

                        // 4. Add/Update VendorInventory
                        // Check if product already exists for this vendor
                        string checkInvSql = "SELECT Quantity FROM VendorInventory WHERE VendorUsername=@VendorUsername AND ProductID=@ProductID";
                        int currentQty = 0;
                        using (SqlCommand checkCmd = new SqlCommand(checkInvSql, conn, tran))
                        {
                            checkCmd.Parameters.AddWithValue("@VendorUsername", vendorUsername);
                            checkCmd.Parameters.AddWithValue("@ProductID", productId);
                            object val = checkCmd.ExecuteScalar();
                            if (val != null && val != DBNull.Value)
                                currentQty = Convert.ToInt32(val);
                        }

                        if (currentQty > 0)
                        {
                            // Update existing
                            string updateInvSql = "UPDATE VendorInventory SET Quantity = Quantity + @Quantity WHERE VendorUsername=@VendorUsername AND ProductID=@ProductID";
                            using (SqlCommand updateInvCmd = new SqlCommand(updateInvSql, conn, tran))
                            {
                                updateInvCmd.Parameters.AddWithValue("@Quantity", quantity);
                                updateInvCmd.Parameters.AddWithValue("@VendorUsername", vendorUsername);
                                updateInvCmd.Parameters.AddWithValue("@ProductID", productId);
                                updateInvCmd.ExecuteNonQuery();
                            }
                        }
                        else
                        {
                            // Insert new
                            string invSql = @"INSERT INTO VendorInventory
                                (VendorUsername, ProductID, ProductName, Category, Description, ProductImage, FarmerUsername, Quantity, Price)
                                VALUES (@VendorUsername, @ProductID, @ProductName, @Category, @Description, @ProductImage, @FarmerUsername, @Quantity, NULL)";
                            using (SqlCommand invCmd = new SqlCommand(invSql, conn, tran))
                            {
                                invCmd.Parameters.AddWithValue("@VendorUsername", vendorUsername);
                                invCmd.Parameters.AddWithValue("@ProductID", productId);
                                invCmd.Parameters.AddWithValue("@ProductName", productName);
                                invCmd.Parameters.AddWithValue("@Category", category);
                                invCmd.Parameters.AddWithValue("@Description", description);
                                invCmd.Parameters.AddWithValue("@ProductImage", (object)productImage ?? DBNull.Value);
                                invCmd.Parameters.AddWithValue("@FarmerUsername", farmerUser);
                                invCmd.Parameters.AddWithValue("@Quantity", quantity);
                                invCmd.ExecuteNonQuery();
                            }
                        }

                        tran.Commit();

                        MessageBox.Show("Payment completed and inventory updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        txtAcNumber.Clear();
                        txtAmount.Clear();
                        txtPin.Text = string.Empty;
                        comboMethod.SelectedIndex = 0;
                        this.Close();
                    }
                    catch (Exception ex2)
                    {
                        tran.Rollback();
                        MessageBox.Show("Database error: " + ex2.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database connection error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private int GetProductStock(int productId)
        {
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string sql = "SELECT Quantity FROM Product WHERE Id=@Id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", productId);
                        object val = cmd.ExecuteScalar();
                        if (val != null && val != DBNull.Value)
                            return Convert.ToInt32(val);
                    }
                }
            }
            catch { }
            return 0;
        }
    }
}
