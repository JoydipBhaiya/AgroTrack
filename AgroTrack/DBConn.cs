using System.Data.SqlClient;

namespace AgroTrack
{
    public static class DBConn
    {
        // Change your connection string here
        private static string connStr = @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=C:\Users\ASUS\Downloads\AgroTrack.mdf;";

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(connStr);
        }
    }
}
