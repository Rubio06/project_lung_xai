using _3.DataLayer.Database;
using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using _3.DataLayer.Procedures;
using Microsoft.Data.SqlClient;
using System.Data;

namespace _3.DataLayer.Repositories
{
    public class UserDL : BaseDL, IUserDL
    {
        // Errores de SQL Server por clave unica / indice unico repetido
        private const int SqlUniqueConstraint = 2627;
        private const int SqlUniqueIndex = 2601;

        public UserDL(ISqlConnectionFactory connectionFactory) : base(connectionFactory)
        {
        }

        public async Task<List<UserEntities>> GetAllAsync()
        {
            var users = new List<UserEntities>();

            using var cn = await OpenConnectionAsync();

            using var command = StoredProcedure(cn, StoredProcedures.SP_LIST_USERS);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                users.Add(new UserEntities
                {
                    cod_user = Convert.ToInt32(reader["cod_user"]),
                    username = reader["username"].ToString()!,
                    name = reader["name"].ToString()!,
                    first_name = reader["first_name"].ToString()!,
                    email = reader["email"].ToString()!,
                    state = reader["state"].ToString()!.Trim(),
                    registration_date = Convert.ToDateTime(reader["registration_date"]),
                    cod_role = Convert.ToInt32(reader["cod_role"]),
                    name_role = reader["name_role"].ToString()!,
                    last_login = reader["last_login"] == DBNull.Value ? null : Convert.ToDateTime(reader["last_login"]),
                    lockout_until = reader["lockout_until"] == DBNull.Value ? null : Convert.ToDateTime(reader["lockout_until"]),
                    is_locked = Convert.ToBoolean(reader["is_locked"]),
                    must_change_password = Convert.ToBoolean(reader["must_change_password"]),
                    mfa_enabled = Convert.ToBoolean(reader["mfa_enabled"]),
                    mfa_required = Convert.ToBoolean(reader["mfa_required"]),
                });
            }

            return users;
        }

        public async Task<List<RoleEntities>> GetRolesAsync()
        {
            var roles = new List<RoleEntities>();

            using var cn = await OpenConnectionAsync();

            using var command = StoredProcedure(cn, StoredProcedures.SP_GET_ROLES);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                roles.Add(new RoleEntities
                {
                    cod_role = Convert.ToInt32(reader["cod_role"]),
                    name = reader["name"].ToString()!,
                    description = reader["description"] == DBNull.Value ? null : reader["description"].ToString(),
                });
            }

            return roles;
        }

        public async Task<int> InsertAsync(UserSaveEntities user)
        {
            using var cn = await OpenConnectionAsync();

            using var command = StoredProcedure(cn, StoredProcedures.SP_INSERT_USER);
            command.Parameters.Add("@username", SqlDbType.VarChar, 50).Value = user.username;
            command.Parameters.Add("@name", SqlDbType.VarChar, 100).Value = user.name;
            command.Parameters.Add("@first_name", SqlDbType.VarChar, 150).Value = user.first_name;
            command.Parameters.Add("@email", SqlDbType.VarChar, 150).Value = user.email;
            command.Parameters.Add("@password_hash", SqlDbType.VarChar, 255).Value = user.password_hash;
            command.Parameters.Add("@cod_role", SqlDbType.Int).Value = user.cod_role;

            return await ExecuteResultAsync(command);
        }

        public async Task<int> UpdateAsync(UserSaveEntities user)
        {
            using var cn = await OpenConnectionAsync();

            using var command = StoredProcedure(cn, StoredProcedures.SP_UPDATE_USER);
            command.Parameters.Add("@cod_user", SqlDbType.Int).Value = user.cod_user;
            command.Parameters.Add("@name", SqlDbType.VarChar, 100).Value = user.name;
            command.Parameters.Add("@first_name", SqlDbType.VarChar, 150).Value = user.first_name;
            command.Parameters.Add("@email", SqlDbType.VarChar, 150).Value = user.email;
            command.Parameters.Add("@cod_role", SqlDbType.Int).Value = user.cod_role;

            return await ExecuteResultAsync(command);
        }

        public async Task<int> UpdateStateAsync(int cod_user, string state)
        {
            using var cn = await OpenConnectionAsync();

            using var command = StoredProcedure(cn, StoredProcedures.SP_UPDATE_USER_STATE);
            command.Parameters.Add("@cod_user", SqlDbType.Int).Value = cod_user;
            command.Parameters.Add("@state", SqlDbType.VarChar, 3).Value = state;

            return await ExecuteResultAsync(command);
        }

        /// <summary>
        /// Ejecuta un SP que devuelve una columna "result".
        /// Si dos peticiones crean el mismo usuario a la vez, el SP no lo detecta pero la
        /// restriccion UNIQUE de la tabla si: se traduce a <see cref="UserDbResult.Duplicado"/>.
        /// </summary>
        private static async Task<int> ExecuteResultAsync(SqlCommand command)
        {
            try
            {
                var result = await command.ExecuteScalarAsync();
                return Convert.ToInt32(result);
            }
            catch (SqlException ex) when (ex.Number is SqlUniqueConstraint or SqlUniqueIndex)
            {
                // El nombre de la restriccion no indica la columna: codigo generico
                return UserDbResult.Duplicado;
            }
        }
    }
}
