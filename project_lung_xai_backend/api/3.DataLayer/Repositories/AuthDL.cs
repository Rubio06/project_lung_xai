using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Threading.Tasks;
using _3.DataLayer.Procedures;

namespace _3.DataLayer.Repositories
{
    public class AuthDL : IAuthDL
    {
        private readonly string _connectionString;

        public AuthDL(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<AuthEntities?> GetAllWhereAsync(string username)
        {
            AuthEntities? user = null;

            using (var cn = new SqlConnection(_connectionString))
            {
                await cn.OpenAsync();

                using var command = new SqlCommand(StoredProcedures.SP_VALIDATE_USER, cn);
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@username", SqlDbType.VarChar, 100).Value = username;

                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        user = new AuthEntities()
                        {
                            cod_user = Convert.ToInt32(reader["cod_user"]),
                            username = reader["username"].ToString()!,
                            name = reader["name"].ToString()!,
                            email = reader["email"] != DBNull.Value ? reader["email"].ToString() : null,
                            cod_role = Convert.ToInt32(reader["cod_role"]),
                            password_hash = reader["password_hash"].ToString()!,
                            state = reader["state"] != DBNull.Value ? reader["state"].ToString()!.Trim() : "",
                            name_role = reader["name_role"].ToString()!,
                            session_version = Convert.ToInt32(reader["session_version"]),
                            last_login = reader["last_login"] == DBNull.Value ? null : Convert.ToDateTime(reader["last_login"]),
                            lockout_until = reader["lockout_until"] == DBNull.Value ? null : Convert.ToDateTime(reader["lockout_until"]),
                            is_locked = Convert.ToBoolean(reader["is_locked"]),
                            lock_seconds_left = Convert.ToInt32(reader["lock_seconds_left"]),
                            must_change_password = Convert.ToBoolean(reader["must_change_password"]),
                        };
                    }
                }
            }

            return user;
        }

        public async Task<AuthEntities?> GetByIdAsync(int cod_user)
        {
            AuthEntities? user = null;
            using (var cn = new SqlConnection(_connectionString))
            {
                await cn.OpenAsync();
                using var command = new SqlCommand(StoredProcedures.SP_GET_USER_BY_ID, cn);
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@cod_user", SqlDbType.Int).Value = cod_user;
                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        user = new AuthEntities()
                        {
                            cod_user = Convert.ToInt32(reader["cod_user"]),
                            username = reader["username"].ToString()!,
                            name = reader["name"].ToString()!,
                            first_name = reader["first_name"] != DBNull.Value ? reader["first_name"].ToString()! : "",
                            state = reader["state"] != DBNull.Value ? reader["state"].ToString()!.Trim() : "",
                            email = reader["email"] != DBNull.Value ? reader["email"].ToString() : null,
                            cod_role = Convert.ToInt32(reader["cod_role"]),
                            password_hash = reader["password_hash"].ToString()!,
                            name_role = reader["name_role"].ToString()!,
                            session_version = Convert.ToInt32(reader["session_version"]),
                            last_login = reader["last_login"] == DBNull.Value ? null : Convert.ToDateTime(reader["last_login"]),
                            lockout_until = reader["lockout_until"] == DBNull.Value ? null : Convert.ToDateTime(reader["lockout_until"]),
                            is_locked = Convert.ToBoolean(reader["is_locked"]),
                            lock_seconds_left = Convert.ToInt32(reader["lock_seconds_left"]),
                            must_change_password = Convert.ToBoolean(reader["must_change_password"]),
                        };
                    }
                }
            }
            return user;
        }

        public async Task<bool> UpdatePasswordAsync(int cod_user, string password_hash)
        {
            using (var cn = new SqlConnection(_connectionString))
            {
                await cn.OpenAsync();
                const string query = "UPDATE [dbo].[UNIQUE_USER] SET password_hash = @password_hash, session_version = session_version + 1, failed_attempts = 0, lockout_until = NULL, must_change_password = 0 WHERE cod_user = @cod_user";
                using var command = new SqlCommand(query, cn);
                command.Parameters.Add("@password_hash", SqlDbType.VarChar, 255).Value = password_hash;
                command.Parameters.Add("@cod_user", SqlDbType.Int).Value = cod_user;

                var rows = await command.ExecuteNonQueryAsync();
                return rows > 0;
            }
        }

        public async Task<int> RevokeSessionsAsync(int cod_user)
        {
            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();

            using var command = new SqlCommand(StoredProcedures.SP_REVOKE_USER_SESSIONS, cn);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.Add("@cod_user", SqlDbType.Int).Value = cod_user;

            return Convert.ToInt32(await command.ExecuteScalarAsync());
        }

        public async Task<(int attempts, bool locked)> RegisterLoginFailureAsync(int cod_user, int maxAttempts, int lockMinutes)
        {
            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();

            using var command = new SqlCommand(StoredProcedures.SP_REGISTER_LOGIN_FAILURE, cn);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.Add("@cod_user", SqlDbType.Int).Value = cod_user;
            command.Parameters.Add("@max_attempts", SqlDbType.Int).Value = maxAttempts;
            command.Parameters.Add("@lock_minutes", SqlDbType.Int).Value = lockMinutes;

            using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return (0, false);
            return (Convert.ToInt32(reader["failed_attempts"]), Convert.ToBoolean(reader["locked"]));
        }

        public async Task RegisterLoginSuccessAsync(int cod_user)
        {
            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();

            using var command = new SqlCommand(StoredProcedures.SP_REGISTER_LOGIN_SUCCESS, cn);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.Add("@cod_user", SqlDbType.Int).Value = cod_user;
            await command.ExecuteNonQueryAsync();
        }

        public async Task<int> UnlockAsync(int cod_user)
        {
            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();

            using var command = new SqlCommand(StoredProcedures.SP_UNLOCK_USER, cn);
            command.CommandType = CommandType.StoredProcedure;
            command.Parameters.Add("@cod_user", SqlDbType.Int).Value = cod_user;
            return Convert.ToInt32(await command.ExecuteScalarAsync());
        }
    }
}