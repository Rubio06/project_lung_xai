using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using _3.DataLayer.Procedures;
using Microsoft.Data.SqlClient;
using System.Data;

namespace _3.DataLayer.Repositories
{
    public class PermissionDL : IPermissionDL
    {
        private readonly string _connectionString;

        public PermissionDL(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<List<PermissionRouteEntities>> ListRoutesAsync()
        {
            var list = new List<PermissionRouteEntities>();

            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();
            using var command = new SqlCommand(StoredProcedures.SP_LIST_ROUTES, cn) { CommandType = CommandType.StoredProcedure };

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new PermissionRouteEntities
                {
                    cod_route = Convert.ToInt32(reader["cod_route"]),
                    route_name = reader["route_name"].ToString()!,
                    route_path = reader["route_path"].ToString()!,
                    description = reader["description"] == DBNull.Value ? null : reader["description"].ToString(),
                    cod_route_parent = reader["cod_route_parent"] == DBNull.Value ? null : Convert.ToInt32(reader["cod_route_parent"]),
                    icon_name = reader["icon_name"] == DBNull.Value ? null : reader["icon_name"].ToString(),
                });
            }
            return list;
        }

        public async Task<List<RoleRouteEntities>> ListRoleRoutesAsync()
        {
            var list = new List<RoleRouteEntities>();

            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();
            using var command = new SqlCommand(StoredProcedures.SP_LIST_ROLE_ROUTES, cn) { CommandType = CommandType.StoredProcedure };

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new RoleRouteEntities
                {
                    cod_role = Convert.ToInt32(reader["cod_role"]),
                    cod_route = Convert.ToInt32(reader["cod_route"]),
                });
            }
            return list;
        }

        public async Task<int> SetRoleRoutesAsync(int cod_role, IEnumerable<int> routes)
        {
            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();
            using var command = new SqlCommand(StoredProcedures.SP_SET_ROLE_ROUTES, cn) { CommandType = CommandType.StoredProcedure };
            command.Parameters.Add("@cod_role", SqlDbType.Int).Value = cod_role;
            command.Parameters.Add("@routes", SqlDbType.VarChar, 1000).Value = string.Join(",", routes);

            return Convert.ToInt32(await command.ExecuteScalarAsync());
        }

        public async Task<List<RoleAdminEntities>> ListRolesAsync()
        {
            var list = new List<RoleAdminEntities>();

            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();
            using var command = new SqlCommand(StoredProcedures.SP_LIST_ROLES_ADMIN, cn) { CommandType = CommandType.StoredProcedure };

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new RoleAdminEntities
                {
                    cod_role = Convert.ToInt32(reader["cod_role"]),
                    name = reader["name"].ToString()!,
                    description = reader["description"] == DBNull.Value ? null : reader["description"].ToString(),
                    state = reader["state"] == DBNull.Value ? "" : reader["state"].ToString()!.Trim(),
                    active_users = Convert.ToInt32(reader["active_users"]),
                    total_users = Convert.ToInt32(reader["total_users"]),
                    mfa_required = Convert.ToBoolean(reader["mfa_required"]),
                });
            }
            return list;
        }

        public async Task<int> InsertRoleAsync(string name, string? description, bool mfaRequired, string? user)
        {
            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();
            using var command = new SqlCommand(StoredProcedures.SP_INSERT_ROLE, cn) { CommandType = CommandType.StoredProcedure };
            command.Parameters.Add("@name", SqlDbType.VarChar, 50).Value = name;
            command.Parameters.Add("@description", SqlDbType.VarChar, 200).Value = (object?)description ?? DBNull.Value;
            command.Parameters.Add("@user", SqlDbType.VarChar, 20).Value = Cut(user, 20);
            command.Parameters.Add("@mfa_required", SqlDbType.Bit).Value = mfaRequired;
            return Convert.ToInt32(await command.ExecuteScalarAsync());
        }

        public async Task<int> UpdateRoleAsync(int cod_role, string name, string? description, bool mfaRequired, string? user)
        {
            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();
            using var command = new SqlCommand(StoredProcedures.SP_UPDATE_ROLE, cn) { CommandType = CommandType.StoredProcedure };
            command.Parameters.Add("@cod_role", SqlDbType.Int).Value = cod_role;
            command.Parameters.Add("@name", SqlDbType.VarChar, 50).Value = name;
            command.Parameters.Add("@description", SqlDbType.VarChar, 200).Value = (object?)description ?? DBNull.Value;
            command.Parameters.Add("@user", SqlDbType.VarChar, 20).Value = Cut(user, 20);
            command.Parameters.Add("@mfa_required", SqlDbType.Bit).Value = mfaRequired;
            return Convert.ToInt32(await command.ExecuteScalarAsync());
        }

        public async Task<int> UpdateRoleStateAsync(int cod_role, string state, string? user)
        {
            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();
            using var command = new SqlCommand(StoredProcedures.SP_UPDATE_ROLE_STATE, cn) { CommandType = CommandType.StoredProcedure };
            command.Parameters.Add("@cod_role", SqlDbType.Int).Value = cod_role;
            command.Parameters.Add("@state", SqlDbType.Char, 3).Value = state;
            command.Parameters.Add("@user", SqlDbType.VarChar, 20).Value = Cut(user, 20);
            return Convert.ToInt32(await command.ExecuteScalarAsync());
        }

        private static object Cut(string? value, int max) =>
            string.IsNullOrWhiteSpace(value) ? DBNull.Value : (value.Length > max ? value[..max] : value);

        public async Task<bool> RoleHasRouteAsync(int cod_role, string route_path)
        {
            using var cn = new SqlConnection(_connectionString);
            await cn.OpenAsync();
            using var command = new SqlCommand(StoredProcedures.SP_ROLE_HAS_ROUTE, cn) { CommandType = CommandType.StoredProcedure };
            command.Parameters.Add("@cod_role", SqlDbType.Int).Value = cod_role;
            command.Parameters.Add("@route_path", SqlDbType.VarChar, 100).Value = route_path;

            return Convert.ToBoolean(await command.ExecuteScalarAsync());
        }
    }
}
