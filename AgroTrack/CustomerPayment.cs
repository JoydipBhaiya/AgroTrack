using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class CustomerPayment : Form
    {
        string customerUsername;

        public CustomerPayment(string customerUsername)
        {
            InitializeComponent();
            this.customerUsername = customerUsername;
        }

        private void CustomerPayment_Load(object sender, EventArgs e)
        {
            decimal total = GetCartTotal();
            txtAmount.Text = total.ToString("0.00");
            txtAmount.ReadOnly = true;

            comboMethod.Items.Clear();
            comboMethod.Items.AddRange(new string[] { "Bkash", "Nagad", "Card", "Rocket" });
            comboMethod.SelectedIndex = 0;
        }

        private decimal GetCartTotal()
        {
            decimal total = 0;
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT SUM(Quantity * Price) FROM CustomerCart WHERE CustomerUsername=@CustomerUsername";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@CustomerUsername", customerUsername);
                        object val = cmd.ExecuteScalar();
                        if (val != null && val != DBNull.Value)
                            total = Convert.ToDecimal(val);
                    }
                }
            }
            catch { }
            return total;
        }

        private DataTable GetCartItems()
        {
            DataTable dt = new DataTable();
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string sql = @"SELECT VendorUsername, VendorInventoryId AS ProductID, Quantity, Price
                                   FROM CustomerCart WHERE CustomerUsername=@CustomerUsername";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@CustomerUsername", customerUsername);
                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }
            }
            catch { }
            return dt;
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtAcNumber.Text) || comboMethod.SelectedIndex < 0)
            {
                MessageBox.Show("Please fill all fields and select a payment method.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            decimal total = GetCartTotal();
            if (total <= 0)
            {
                MessageBox.Show("Your cart is empty!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string acNumber = txtAcNumber.Text.Trim();
            string payMethod = comboMethod.SelectedItem.ToString();
            DataTable cartItems = GetCartItems();

            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    SqlTransaction tran = conn.BeginTransaction();

                    try
                    {
                        // For each cart item
                        foreach (DataRow row in cartItems.Rows)
                        {
                            string vendor = row["VendorUsername"].ToString();
                            int productId = Convert.ToInt32(row["ProductID"]);
                            int qty = Convert.ToInt32(row["Quantity"]);
                            decimal price = Convert.ToDecimal(row["Price"]);
                            decimal amount = qty * price;

                            // Insert into VendorSales
                            string salesSql = @"INSERT INTO VendorSales 
                                (VendorUsername, CustomerUsername, ProductID, Quantity, Amount, PaymentMethod, AcNumber)
                                VALUES (@VendorUsername, @CustomerUsername, @ProductID, @Quantity, @Amount, @PaymentMethod, @AcNumber)";
                            using (SqlCommand cmd = new SqlCommand(salesSql, conn, tran))
                            {
                                cmd.Parameters.AddWithValue("@VendorUsername", vendor);
                                cmd.Parameters.AddWithValue("@CustomerUsername", customerUsername);
                                cmd.Parameters.AddWithValue("@ProductID", productId);
                                cmd.Parameters.AddWithValue("@Quantity", qty);
                                cmd.Parameters.AddWithValue("@Amount", amount);
                                cmd.Parameters.AddWithValue("@PaymentMethod", payMethod);
                                cmd.Parameters.AddWithValue("@AcNumber", acNumber);
                                cmd.ExecuteNonQuery();
                            }

                            // Insert into CustomerPurchaseHistory
                            string purchaseSql = @"INSERT INTO CustomerPurchaseHistory
                                (CustomerUsername, VendorUsername, ProductID, Quantity, Price, Amount, PaymentMethod, AcNumber)
                                VALUES (@CustomerUsername, @VendorUsername, @ProductID, @Quantity, @Price, @Amount, @PaymentMethod, @AcNumber)";
                            using (SqlCommand cmd = new SqlCommand(purchaseSql, conn, tran))
                            {
                                cmd.Parameters.AddWithValue("@CustomerUsername", customerUsername);
                                cmd.Parameters.AddWithValue("@VendorUsername", vendor);
                                cmd.Parameters.AddWithValue("@ProductID", productId);
                                cmd.Parameters.AddWithValue("@Quantity", qty);
                                cmd.Parameters.AddWithValue("@Price", price);
                                cmd.Parameters.AddWithValue("@Amount", amount);
                                cmd.Parameters.AddWithValue("@PaymentMethod", payMethod);
                                cmd.Parameters.AddWithValue("@AcNumber", acNumber);
                                cmd.ExecuteNonQuery();
                            }

                            // Decrease stock in VendorInventory
                            string updateSql = "UPDATE VendorInventory SET Quantity = Quantity - @Quantity WHERE Id = @ProductID";
                            using (SqlCommand updateCmd = new SqlCommand(updateSql, conn, tran))
                            {
                                updateCmd.Parameters.AddWithValue("@Quantity", qty);
                                updateCmd.Parameters.AddWithValue("@ProductID", productId);
                                updateCmd.ExecuteNonQuery();
                            }
                        }

                        // Clear the cart after payment
                        string clearSql = "DELETE FROM CustomerCart WHERE CustomerUsername=@CustomerUsername";
                        using (SqlCommand clearCmd = new SqlCommand(clearSql, conn, tran))
                        {
                            clearCmd.Parameters.AddWithValue("@CustomerUsername", customerUsername);
                            clearCmd.ExecuteNonQuery();
                        }

                        tran.Commit();

                        MessageBox.Show("Payment completed and sales recorded!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        txtAcNumber.Clear();
                        txtAmount.Clear();
                        txtPin.Clear();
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
    }
}
