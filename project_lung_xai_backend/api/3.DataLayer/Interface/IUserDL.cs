using _3.DataLayer.Entities;

namespace _3.DataLayer.Interface
{
    public interface IUserDL
    {
        Task<List<UserEntities>> GetAllAsync();
        Task<List<RoleEntities>> GetRolesAsync();

        /// <returns>cod_user creado (&gt; 0) o un codigo de <see cref="UserDbResult"/>.</returns>
        Task<int> InsertAsync(UserSaveEntities user);

        /// <returns>cod_user (&gt; 0) o un codigo de <see cref="UserDbResult"/>.</returns>
        Task<int> UpdateAsync(UserSaveEntities user);

        /// <returns>cod_user (&gt; 0) o <see cref="UserDbResult.UsuarioNoExiste"/>.</returns>
        Task<int> UpdateStateAsync(int cod_user, string state);
    }
}
