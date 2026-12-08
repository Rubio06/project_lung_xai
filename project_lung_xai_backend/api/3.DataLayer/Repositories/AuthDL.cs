using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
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
                            mfa_enabled = Convert.ToBoolean(reader["mfa_enabled"]),
                            mfa_required = Convert.ToBoolean(reader["mfa_required"]),
                            recovery_codes_left = Convert.ToInt32(reader["recovery_codes_left"]),
                            mfa_secret = reader["mfa_secret"] == DBNull.Value ? null : reader["mfa_secret"].ToString(),
                            mfa_last_step = reader["mfa_last_step"] == DBNull.Value ? null : Convert.ToInt64(reader["mfa_last_step"]),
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
                            mfa_enabled = Convert.ToBoolean(reader["mfa_enabled"]),
                            mfa_required = Convert.ToBoolean(reader["mfa_required"]),
                            recovery_codes_left = Convert.ToInt32(reader["recovery_codes_left"]),
                            mfa_secret = reader["mfa_secret"] == DBNull.Value ? null : reader["mfa_secret"].ToString(),
                            mfa_last_step = reader["mfa_last_step"] == DBNull.Value ? null : Convert.ToInt64(reader["mfa_last_step"]),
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

        // ----- Verificacion en dos pasos -----

        private async Task<int> ScalarAsync(string procedure, Action<SqlParameterCollection> parameters)
        {
            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();
            using var command = new SqlCommand(procedure, cn) { CommandType = CommandType.StoredProcedure };
            parameters(command.Parameters);
            return Convert.ToInt32(await command.ExecuteScalarAsync());
        }

        public async Task<bool> SetMfaSecretAsync(int cod_user, string encryptedSecret) =>
            await ScalarAsync(StoredProcedures.SP_MFA_SET_SECRET, p =>
            {
                p.Add("@cod_user", SqlDbType.Int).Value = cod_user;
                p.Add("@secret", SqlDbType.VarChar, 255).Value = encryptedSecret;
            }) > 0;

        public async Task<bool> EnableMfaAsync(int cod_user, long step, IEnumerable<string> recoveryHashes) =>
            await ScalarAsync(StoredProcedures.SP_MFA_ENABLE, p =>
            {
                p.Add("@cod_user", SqlDbType.Int).Value = cod_user;
                p.Add("@step", SqlDbType.BigInt).Value = step;
                p.Add("@codes", SqlDbType.VarChar, -1).Value = string.Join(",", recoveryHashes);
            }) == 1;

        public async Task<bool> AcceptMfaStepAsync(int cod_user, long step) =>
            await ScalarAsync(StoredProcedures.SP_MFA_ACCEPT_STEP, p =>
            {
                p.Add("@cod_user", SqlDbType.Int).Value = cod_user;
                p.Add("@step", SqlDbType.BigInt).Value = step;
            }) > 0;

        public async Task<(bool used, int remaining)> UseRecoveryCodeAsync(int cod_user, string codeHash)
        {
            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();
            using var command = new SqlCommand(StoredProcedures.SP_MFA_USE_RECOVERY, cn) { CommandType = CommandType.StoredProcedure };
            command.Parameters.Add("@cod_user", SqlDbType.Int).Value = cod_user;
            command.Parameters.Add("@code_hash", SqlDbType.Char, 64).Value = codeHash;
            using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return (false, 0);
            return (Convert.ToInt32(reader["used"]) > 0, Convert.ToInt32(reader["remaining"]));
        }

        public Task<int> ResetMfaAsync(int cod_user) =>
            ScalarAsync(StoredProcedures.SP_MFA_RESET, p => p.Add("@cod_user", SqlDbType.Int).Value = cod_user);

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