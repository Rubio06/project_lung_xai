using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using Microsoft.Data.SqlClient;
using System.Data;
using _3.DataLayer.Procedures;

namespace _3.DataLayer.Repositories
{
    public class UniqueUserDL : IUniqueUserDL
    {
        private readonly string _connectionString;

        public UniqueUserDL(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<UniqueUser?> GetAllWhereAsync(string username)
        {
            UniqueUser? user = null;

            using (var cn = new SqlConnection(_connectionString))
            {
                await cn.OpenAsync();

                using var command = new SqlCommand(StoredProcedures.SP_VALIDATE_USER, cn);

                command.CommandType = CommandType.StoredProcedure;

                command.Parameters.Add("@username", SqlDbType.VarChar, 50).Value = username;

                using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        user = new UniqueUser()
                        {
                            cod_user = Convert.ToInt32(reader["cod_user"]),
                            username = reader["username"].ToString()!,
                            name = reader["name"].ToString()!,
                            //first_name = reader["first_name"].ToString()!,
                            //state = reader["state"].ToString()!,

                            cod_role = Convert.ToInt32(reader["cod_role"]),
                            password_hash = reader["password_hash"].ToString()!,

                            name_role = reader["name_role"].ToString()!,

                        };
                    }
                }
            }

            return user;
        }

        public async Task<UniqueUser?> GetByIdAsync(int cod_user)
        {
            UniqueUser? user = null;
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
                        user = new  ()
                        {
                            cod_user = Convert.ToInt32(reader["cod_user"]),
                            username = reader["username"].ToString()!,
                            name = reader["name"].ToString()!,
                            first_name = reader["first_name"].ToString()!,
                            state = reader["state"].ToString()!,
                            cod_role = Convert.ToInt32(reader["cod_role"]),
                            password_hash = reader["password_hash"].ToString()!,
                            name_role = reader["name_role"].ToString()!,
                        };
                    }
                }
            }
            return user;
        }

    }
}