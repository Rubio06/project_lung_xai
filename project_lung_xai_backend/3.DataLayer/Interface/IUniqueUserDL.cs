using _3.DataLayer.Entities;
using _3.DataLayer.Repositories;

namespace _3.DataLayer.Interface
{
    public interface IUniqueUserDL
    {
        Task<UniqueUser?> GetAllWhereAsync(string username);
        Task<UniqueUser> GetByIdAsync(int cod_user);

    }
}