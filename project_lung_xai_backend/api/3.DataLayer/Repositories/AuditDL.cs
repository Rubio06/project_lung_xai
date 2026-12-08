using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using _3.DataLayer.Procedures;
using Microsoft.Data.SqlClient;
using System.Data;

namespace _3.DataLayer.Repositories
{
    public class AuditDL : IAuditDL
    {
        private readonly string _connectionString;

        public AuditDL(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task InsertAsync(AuditInsertEntities audit)
        {
            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();

            using var command = new SqlCommand(StoredProcedures.SP_INSERT_AUDIT, cn);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.Add("@cod_user", SqlDbType.Int).Value = (object?)audit.cod_user ?? DBNull.Value;
            command.Parameters.Add("@username", SqlDbType.VarChar, 100).Value = Db(audit.username, 100);
            command.Parameters.Add("@category", SqlDbType.VarChar, 20).Value = audit.category;
            command.Parameters.Add("@action", SqlDbType.VarChar, 40).Value = audit.action;
            command.Parameters.Add("@entity", SqlDbType.VarChar, 40).Value = Db(audit.entity, 40);
            command.Parameters.Add("@entity_id", SqlDbType.VarChar, 50).Value = Db(audit.entity_id, 50);
            command.Parameters.Add("@success", SqlDbType.Bit).Value = audit.success;
            command.Parameters.Add("@ip_address", SqlDbType.VarChar, 45).Value = Db(audit.ip_address, 45);
            command.Parameters.Add("@user_agent", SqlDbType.VarChar, 256).Value = Db(audit.user_agent, 256);
            command.Parameters.Add("@detail", SqlDbType.NVarChar, 1000).Value = Db(audit.detail, 1000);

            await command.ExecuteNonQueryAsync();
        }

        public async Task<AuditPageEntities> ListAsync(AuditFilterEntities filter)
        {
            var result = new AuditPageEntities { page = filter.page, page_size = filter.page_size };

            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();

            using var command = new SqlCommand(StoredProcedures.SP_LIST_AUDIT, cn);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.Add("@date_from", SqlDbType.DateTime2).Value = (object?)filter.date_from ?? DBNull.Value;
            command.Parameters.Add("@date_to", SqlDbType.DateTime2).Value = (object?)filter.date_to ?? DBNull.Value;
            command.Parameters.Add("@search", SqlDbType.VarChar, 100).Value = Db(filter.search, 100);
            command.Parameters.Add("@category", SqlDbType.VarChar, 20).Value = Db(filter.category, 20);
            command.Parameters.Add("@action", SqlDbType.VarChar, 40).Value = Db(filter.action, 40);
            command.Parameters.Add("@success", SqlDbType.Bit).Value = (object?)filter.success ?? DBNull.Value;
            command.Parameters.Add("@page", SqlDbType.Int).Value = filter.page;
            command.Parameters.Add("@page_size", SqlDbType.Int).Value = filter.page_size;

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.total = Convert.ToInt32(reader["total_rows"]);
                result.items.Add(new AuditEntities
                {
                    cod_audit = Convert.ToInt64(reader["cod_audit"]),
                    event_date = Convert.ToDateTime(reader["event_date"]),
                    cod_user = reader["cod_user"] == DBNull.Value ? null : Convert.ToInt32(reader["cod_user"]),
                    username = reader["username"] == DBNull.Value ? null : reader["username"].ToString(),
                    category = reader["category"].ToString()!,
                    action = reader["action"].ToString()!,
                    entity = reader["entity"] == DBNull.Value ? null : reader["entity"].ToString(),
                    entity_id = reader["entity_id"] == DBNull.Value ? null : reader["entity_id"].ToString(),
                    success = Convert.ToBoolean(reader["success"]),
                    ip_address = reader["ip_address"] == DBNull.Value ? null : reader["ip_address"].ToString(),
                    user_agent = reader["user_agent"] == DBNull.Value ? null : reader["user_agent"].ToString(),
                    detail = reader["detail"] == DBNull.Value ? null : reader["detail"].ToString(),
                });
            }

            return result;
        }

        /// <summary>Texto opcional recortado al tamaño de la columna (o NULL).</summary>
        private static object Db(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value)) return DBNull.Value;
            var text = value.Trim();
            return text.Length > maxLength ? text[..maxLength] : text;
        }
    }
}
