using _3.DataLayer.Database;
using Microsoft.Data.SqlClient;
using System.Data;

namespace _3.DataLayer.Repositories
{
    /// <summary>
    /// Base de todos los repositorios: abre la conexion y prepara la llamada al stored procedure.
    /// Uso en un repositorio nuevo:
    /// <code>
    /// using var cn = await OpenConnectionAsync();
    /// using var command = StoredProcedure(cn, StoredProcedures.SP_X);
    /// command.Parameters.Add("@id", SqlDbType.Int).Value = id;
    /// </code>
    /// </summary>
    public abstract class BaseDL
    {
        private readonly ISqlConnectionFactory _connectionFactory;

        protected BaseDL(ISqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        /// <summary>Conexion ya abierta. Quien la pide la libera con <c>using</c>.</summary>
        protected Task<SqlConnection> OpenConnectionAsync() => _connectionFactory.OpenAsync();

        /// <summary>Comando que ejecuta el stored procedure <paramref name="procedure"/>.</summary>
        protected static SqlCommand StoredProcedure(SqlConnection cn, string procedure) =>
            new(procedure, cn) { CommandType = CommandType.StoredProcedure };
    }
}
