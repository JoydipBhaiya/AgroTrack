using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class VendorSales : Form
    {
        string vendorUsername;
        public VendorSales(string vendorUsername)
        {
            InitializeComponent();
            this.vendorUsername = vendorUsername;
            this.dataGridView1.DataBindingComplete += dataGridView1_DataBindingComplete;
        }

        private void VendorSales_Load(object sender, EventArgs e)
        {
            LoadSales();
        }

        private void LoadSales(string customerFilter = "")
        {
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string query = @"SELECT VS.Id, VS.CustomerUsername, VI.ProductName, VS.Quantity, VS.Amount, 
                                            VS.PaymentMethod, VS.AcNumber, VS.PaymentDate
                                     FROM VendorSales VS
                                     JOIN VendorInventory VI ON VS.ProductID = VI.Id
                                     WHERE VS.VendorUsername = @VendorUsername";

                    if (!string.IsNullOrWhiteSpace(customerFilter))
                        query += " AND VS.CustomerUsername LIKE @CustomerUsername";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@VendorUsername", vendorUsername);
                        if (!string.IsNullOrWhiteSpace(customerFilter))
                            cmd.Parameters.AddWithValue("@CustomerUsername", "%" + customerFilter + "%");

                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);

                            dataGridView1.DataSource = dt;
                            dataGridView1.ReadOnly = true;
                            dataGridView1.AllowUserToAddRows = false;
                            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;

                            // Set headers (optional)
                            if (dataGridView1.Columns.Contains("ProductName"))
                                dataGridView1.Columns["ProductName"].HeaderText = "Product Name";
                            if (dataGridView1.Columns.Contains("CustomerUsername"))
                                dataGridView1.Columns["CustomerUsername"].HeaderText = "Customer";
                            if (dataGridView1.Columns.Contains("Quantity"))
                                dataGridView1.Columns["Quantity"].HeaderText = "Quantity";
                            if (dataGridView1.Columns.Contains("Amount"))
                                dataGridView1.Columns["Amount"].HeaderText = "Total Amount";
                            if (dataGridView1.Columns.Contains("PaymentMethod"))
                                dataGridView1.Columns["PaymentMethod"].HeaderText = "Payment Method";
                            if (dataGridView1.Columns.Contains("AcNumber"))
                                dataGridView1.Columns["AcNumber"].HeaderText = "Account Number";
                            if (dataGridView1.Columns.Contains("PaymentDate"))
                                dataGridView1.Columns["PaymentDate"].HeaderText = "Date";
                        }
                    }
                }
                UpdateTotal();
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

        private void UpdateTotal()
        {
            decimal total = 0;
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.Cells["Amount"].Value != DBNull.Value)
                    total += Convert.ToDecimal(row.Cells["Amount"].Value);
            }
            txtTotal.Text = total.ToString("0.00");
        }

        private void dataGridView1_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            UpdateTotal();
        }

        private void VendorSales_Loaded()
        {
            this.dataGridView1.DataBindingComplete += dataGridView1_DataBindingComplete;
        }
    }
}
