
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;

namespace ObuvCompanyApp.Data
{
    public static class Database
    {
        private const string ConnectionString =
            "Server=localhost\\OBUV;" +
            "Database=MyDatabase;" +
            "Integrated Security=True;" +
            "Encrypt=True;" +
            "TrustServerCertificate=True;";

        public static SqlConnection CreateConnection()
        {
            return new SqlConnection(ConnectionString);
        }

        public static async Task TestConnectionAsync()
        {
            await using var connection = CreateConnection();
            await connection.OpenAsync();
        }
    }
}
