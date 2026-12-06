using _3.DataLayer.Entities;
using _3.DataLayer.Repositories;

namespace _3.DataLayer.Interface
{
    public interface IHomeDL
    {
        Task<List<RoutesEntities>> GetAllWhereAsync(int cod_role);

    }
}