using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class CustPuchsHistory : Form
    {
        string customerUsername;

        public CustPuchsHistory(string customerUsername)
        {
            InitializeComponent();
            this.customerUsername = customerUsername;
        }

        private void CustPuchsHistory_Load(object sender, EventArgs e)
        {
            LoadHistory();
        }

        private void LoadHistory(string productNameFilter = "")
        {
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string query = @"SELECT CPH.Id, VI.ProductName, CPH.VendorUsername, CPH.Quantity, 
                                            CPH.Price, CPH.Amount, CPH.PaymentMethod, CPH.AcNumber, CPH.PurchaseDate
                                     FROM CustomerPurchaseHistory CPH
                                     JOIN VendorInventory VI ON CPH.ProductID = VI.Id
                                     WHERE CPH.CustomerUsername = @CustomerUsername";
                    if (!string.IsNullOrWhiteSpace(productNameFilter))
                        query += " AND VI.ProductName LIKE @ProductName";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CustomerUsername", customerUsername);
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

                            // Set headers
                            if (dataGridView1.Columns.Contains("ProductName"))
                                dataGridView1.Columns["ProductName"].HeaderText = "Product Name";
                            if (dataGridView1.Columns.Contains("VendorUsername"))
                                dataGridView1.Columns["VendorUsername"].HeaderText = "Vendor";
                            if (dataGridView1.Columns.Contains("Quantity"))
                                dataGridView1.Columns["Quantity"].HeaderText = "Quantity";
                            if (dataGridView1.Columns.Contains("Price"))
                                dataGridView1.Columns["Price"].HeaderText = "Unit Price";
                            if (dataGridView1.Columns.Contains("Amount"))
                                dataGridView1.Columns["Amount"].HeaderText = "Total";
                            if (dataGridView1.Columns.Contains("PaymentMethod"))
                                dataGridView1.Columns["PaymentMethod"].HeaderText = "Payment Method";
                            if (dataGridView1.Columns.Contains("AcNumber"))
                                dataGridView1.Columns["AcNumber"].HeaderText = "Account Number";
                            if (dataGridView1.Columns.Contains("PurchaseDate"))
                                dataGridView1.Columns["PurchaseDate"].HeaderText = "Purchase Date";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load purchase history: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void txtProductName_TextChanged(object sender, EventArgs e)
        {
            LoadHistory(txtProductName.Text.Trim());
        }
    }
}
