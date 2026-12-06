using _3.DataLayer.Entities;
using System.Threading.Tasks;

namespace _3.DataLayer.Interface
{
    public interface IAuthDL
    {
        Task<AuthEntities?> GetAllWhereAsync(string username);
        Task<AuthEntities?> GetByIdAsync(int cod_user);
        Task<bool> UpdatePasswordAsync(int cod_user, string password_hash);
    }
}