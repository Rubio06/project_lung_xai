using _3.DataLayer.Database;
using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using Microsoft.Data.SqlClient;
using System.Data;
using _3.DataLayer.Procedures;

namespace _3.DataLayer.Repositories
{
    public class HomeDL : BaseDL, IHomeDL
    {
        public HomeDL(ISqlConnectionFactory connectionFactory) : base(connectionFactory)
        {
        }

        public async Task<List<RoutesEntities>> GetAllWhereAsync(int cod_role)
        {
            var routes = new List<RoutesEntities>();

            using (var cn = await OpenConnectionAsync())
            {
                using var command = StoredProcedure(cn, StoredProcedures.SP_GET_ROUTES);
                command.Parameters.Add("@cod_role", SqlDbType.Int).Value = cod_role;

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync()) // <- cambio clave: while en vez de if
                    {
                        routes.Add(new RoutesEntities()
                        {
                            cod_route = Convert.ToInt32(reader["cod_route"]),
                            route_name = reader["route_name"].ToString()!,
                            route_path = reader["route_path"].ToString()!,
                            description = reader["description"] == DBNull.Value
                                ? null!
                                : reader["description"].ToString()!,
                            cod_route_parent = reader["cod_route_parent"] == DBNull.Value
                                ? (int?)null
                                : Convert.ToInt32(reader["cod_route_parent"]),

                            icon_name = reader["icon_name"].ToString()!,

                        });
                    }
                }
            }

            return routes; // <- lista completa, nunca null (aunque esté vacía)
        }
    }
}

