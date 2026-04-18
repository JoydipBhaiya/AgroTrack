using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class FarmerSales : Form
    {
        string farmerUsername;

        public FarmerSales(string farmerUsername)
        {
            InitializeComponent();
            this.farmerUsername = farmerUsername;
        }

        private void FarmerSales_Load(object sender, EventArgs e)
        {
            LoadSales();
        }

        private void LoadSales(string vendorNameFilter = "")
        {
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string query = @"SELECT 
                                        VendorUsername, 
                                        AcNumber, 
                                        Amount, 
                                        PaymentMethod, 
                                        PaymentDate 
                                     FROM FarmerSales
                                     WHERE FarmerUsername = @FarmerUsername";

                    if (!string.IsNullOrWhiteSpace(vendorNameFilter))
                    {
                        query += " AND VendorUsername LIKE @VendorName";
                    }

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@FarmerUsername", farmerUsername);
                        if (!string.IsNullOrWhiteSpace(vendorNameFilter))
                            cmd.Parameters.AddWithValue("@VendorName", "%" + vendorNameFilter + "%");

                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);

                            dataGridView1.DataSource = dt;
                            dataGridView1.ReadOnly = true;
                            dataGridView1.AllowUserToAddRows = false;
                            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;

                            dataGridView1.Columns["VendorUsername"].HeaderText = "Vendor Name";
                            dataGridView1.Columns["AcNumber"].HeaderText = "Account Number";
                            dataGridView1.Columns["Amount"].HeaderText = "Amount";
                            dataGridView1.Columns["PaymentMethod"].HeaderText = "Payment Method";
                            dataGridView1.Columns["PaymentDate"].HeaderText = "Payment Date";
                        }
                    }
                }
                CalculateTotal();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load sales: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void txtVendorname_TextChanged(object sender, EventArgs e)
        {
            LoadSales(txtVendorname.Text.Trim());
        }

        private void CalculateTotal()
        {
            decimal total = 0;
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.Cells["Amount"].Value != DBNull.Value)
                    total += Convert.ToDecimal(row.Cells["Amount"].Value);
            }
            txtTotal.Text = total.ToString("0.00");
        }

        private void txtTotal_TextChanged(object sender, EventArgs e)
        {
            // Nothing needed here, total is set programmatically
        }
    }
}
