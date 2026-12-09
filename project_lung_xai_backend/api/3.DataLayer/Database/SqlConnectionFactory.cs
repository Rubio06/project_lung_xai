using Microsoft.Data.SqlClient;

namespace _3.DataLayer.Database
{
    /// <summary>Abre conexiones a SQL Server. Unico sitio que conoce la cadena de conexion.</summary>
    public interface ISqlConnectionFactory
    {
        Task<SqlConnection> OpenAsync();
    }

    public class SqlConnectionFactory : ISqlConnectionFactory
    {
        private readonly string _connectionString;

        public SqlConnectionFactory(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Falta la cadena de conexion 'ConnectionStrings:sqlString'.");
            _connectionString = connectionString;
        }

        public async Task<SqlConnection> OpenAsync()
        {
            var cn = new SqlConnection(_connectionString);
            try
            {
                await cn.OpenAsync();
                return cn;
            }
            catch
            {
                await cn.DisposeAsync();
                throw;
            }
        }
    }
}
