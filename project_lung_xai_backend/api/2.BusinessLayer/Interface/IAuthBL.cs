using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using _3.DataLayer.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _2.BusinessLayer.Interface
{
    public interface IAuthBL
    {
        Task<AuthEntities?> LoginAsync(string username);
        string GenerateToken(AuthEntities user);

        Task<AuthEntities?> LoginAsync(string username, string password);
        Task<AuthEntities?> GetByIdAsync(int cod_user);
        Task<bool> ResetPasswordAsync(int cod_user, string newPassword);

        /// <summary>
        /// El usuario cambia su propia contrasena (obligatorio en el primer ingreso o voluntario).
        /// Cierra sus otras sesiones y devuelve el usuario actualizado para emitir un token nuevo.
        /// Lanza BusinessException si la actual es incorrecta o la nueva no cumple la politica.
        /// </summary>
        Task<AuthEntities> ChangePasswordAsync(int cod_user, string currentPassword, string newPassword);

        // ----- Verificacion en dos pasos (MFA) -----

        /// <summary>
        /// Segundo paso del login: codigo de 6 digitos de la app o un codigo de recuperacion.
        /// null si el codigo es incorrecto (suma al bloqueo). Lanza BusinessException si el paso expiro
        /// y AccountLockedException si la cuenta queda o esta bloqueada.
        /// </summary>
        Task<AuthEntities?> VerifyMfaAsync(int cod_user, int sessionVersion, string code);

        /// <summary>Genera un secreto nuevo (pendiente) y devuelve el secreto en base32 y el enlace otpauth:// del QR.</summary>
        Task<(string secret, string uri)> BeginMfaSetupAsync(int cod_user);

        /// <summary>Confirma con un codigo de la app, activa el MFA y devuelve los codigos de recuperacion (se muestran una vez).</summary>
        Task<(AuthEntities user, List<string> recoveryCodes)> EnableMfaAsync(int cod_user, string code);
    }
}

