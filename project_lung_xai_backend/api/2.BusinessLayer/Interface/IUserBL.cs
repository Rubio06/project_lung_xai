using _3.DataLayer.Entities;

namespace _2.BusinessLayer.Interface
{
    /// <summary>
    /// Administracion de usuarios. Lanza excepciones de _4.Common.Exceptions:
    /// BusinessException (400), ConflictException (409) y NotFoundException (404).
    /// </summary>
    public interface IUserBL
    {
        Task<List<UserEntities>> GetAllAsync();
        Task<List<RoleEntities>> GetRolesAsync();

        Task<int> CreateAsync(string username, string name, string first_name, string email,
                              string password, int cod_role);

        /// <param name="currentUserId">Administrador que hace el cambio (sale del token).</param>
        Task UpdateAsync(int cod_user, string name, string first_name, string email, int cod_role,
                         int currentUserId);

        Task ChangeStateAsync(int cod_user, bool active, int currentUserId);

        /// <summary>Envia al usuario un enlace para que elija su nueva contrasena.</summary>
        Task SendPasswordResetAsync(int cod_user);

        /// <summary>Cierra todas las sesiones abiertas del usuario (no se permite sobre uno mismo).</summary>
        Task RevokeSessionsAsync(int cod_user, int currentUserId);

        /// <summary>Quita el bloqueo por intentos fallidos.</summary>
        Task UnlockAsync(int cod_user);

        /// <summary>
        /// Restablece la verificacion en dos pasos (el usuario perdio el celular): la desactiva,
        /// borra sus codigos de recuperacion y cierra sus sesiones. No se permite sobre uno mismo.
        /// </summary>
        Task ResetMfaAsync(int cod_user, int currentUserId);
    }
}
