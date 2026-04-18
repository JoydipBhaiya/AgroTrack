using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Forms;

namespace AgroTrack
{
    public partial class UserManagement : Form
    {
        public UserManagement()
        {
            InitializeComponent();
        }

        private void UserManagement_Load(object sender, EventArgs e)
        {
            LoadUsers();
        }

        private void LoadUsers(string filter = "")
        {
            try
            {
                using (SqlConnection conn = DBConn.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT Name, Username, Role, Mobile, NID, ProfileImage FROM UserTable WHERE deleted=0";


                    if (!string.IsNullOrWhiteSpace(filter))
                    {
                        query += " AND Name LIKE @filter";
                    }

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        if (!string.IsNullOrWhiteSpace(filter))
                            cmd.Parameters.AddWithValue("@filter", "%" + filter + "%");

                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);

                            dataGridView1.DataSource = dt;
                            dataGridView1.ReadOnly = true; // Set grid as read-only
                            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells; // Fit columns
                            dataGridView1.AllowUserToAddRows = false;
                            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;




                            dataGridView1.Columns["Name"].HeaderText = "Name";
                            dataGridView1.Columns["Username"].HeaderText = "Username";
                            dataGridView1.Columns["Role"].HeaderText = "Role";
                            dataGridView1.Columns["Mobile"].HeaderText = "Mobile Number";
                            dataGridView1.Columns["NID"].HeaderText = "NID";
                            dataGridView1.Columns["ProfileImage"].HeaderText = "Profile Picture";


                            // Set the ProfileImage column to display as image, not byte[]
                            if (dataGridView1.Columns["ProfileImage"] != null)
                            {
                                DataGridViewImageColumn imgCol = (DataGridViewImageColumn)dataGridView1.Columns["ProfileImage"];
                                imgCol.ImageLayout = DataGridViewImageCellLayout.Zoom;
                            }

                            dataGridView1.RowTemplate.Height = 80; // Adjust for image visibility

                            // Now convert byte[] to Image for display
                            foreach (DataGridViewRow dgvr in dataGridView1.Rows)
                            {
                                if (dgvr.Cells["ProfileImage"].Value != DBNull.Value && dgvr.Cells["ProfileImage"].Value != null)
                                {
                                    byte[] imgBytes = dgvr.Cells["ProfileImage"].Value as byte[];
                                    if (imgBytes != null && imgBytes.Length > 0)
                                    {
                                        using (MemoryStream ms = new MemoryStream(imgBytes))
                                        {
                                            dgvr.Cells["ProfileImage"].Value = Image.FromStream(ms);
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
                MessageBox.Show("Failed to load users: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }



        private void button1_Click(object sender, EventArgs e)
        {
            // For the selected User
            if (dataGridView1.SelectedRows.Count > 0)
            {
                string selectedUsername = dataGridView1.SelectedRows[0].Cells["Username"].Value.ToString();
                Profile p = new Profile(selectedUsername);
                p.ShowDialog(); // or p.Show() if you prefer
            }
            else
            {
                MessageBox.Show("Please select a user to view/edit their profile.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }


        private void button2_Click(object sender, EventArgs e)
        {
            // Delete selected user (soft delete)
            if (dataGridView1.SelectedRows.Count > 0)
            {
                string selectedUsername = dataGridView1.SelectedRows[0].Cells["Username"].Value.ToString();

                var result = MessageBox.Show($"Are you sure you want to delete user '{selectedUsername}'?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (result == DialogResult.Yes)
                {
                    try
                    {
                        using (SqlConnection conn = DBConn.GetConnection())
                        {
                            conn.Open();
                            string sql = "UPDATE UserTable SET deleted=1 WHERE Username=@Username";
                            using (SqlCommand cmd = new SqlCommand(sql, conn))
                            {
                                cmd.Parameters.AddWithValue("@Username", selectedUsername);
                                int rows = cmd.ExecuteNonQuery();
                                if (rows > 0)
                                {
                                    MessageBox.Show("User deleted successfully!", "Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                    LoadUsers(txtUsername.Text.Trim());
                                }
                                else
                                {
                                    MessageBox.Show("User not found or could not be deleted.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Failed to delete user: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Please select a user to delete.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void txtUsername_TextChanged(object sender, EventArgs e)
        {
            // Live search by name
            LoadUsers(txtUsername.Text.Trim());
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            // button add
            AddNewUser ad = new AddNewUser();
            ad.ShowDialog();            
        }
    }
}
