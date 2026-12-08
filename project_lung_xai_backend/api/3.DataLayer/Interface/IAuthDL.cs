using _3.DataLayer.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace _3.DataLayer.Interface
{
    public interface IAuthDL
    {
        Task<AuthEntities?> GetAllWhereAsync(string username);
        Task<AuthEntities?> GetByIdAsync(int cod_user);
        Task<bool> UpdatePasswordAsync(int cod_user, string password_hash);
        /// <summary>Invalida todos los tokens del usuario. Devuelve cod_user o -4 si no existe.</summary>
        Task<int> RevokeSessionsAsync(int cod_user);

        /// <summary>Suma un intento fallido; al llegar a maxAttempts bloquea la cuenta lockMinutes minutos.</summary>
        Task<(int attempts, bool locked)> RegisterLoginFailureAsync(int cod_user, int maxAttempts, int lockMinutes);
        /// <summary>Limpia los intentos fallidos y guarda la fecha del ultimo acceso.</summary>
        Task RegisterLoginSuccessAsync(int cod_user);
        /// <summary>Quita el bloqueo. Devuelve cod_user o -4 si no existe.</summary>
        Task<int> UnlockAsync(int cod_user);

        // ----- Verificacion en dos pasos (MFA) -----
        /// <summary>Guarda el secreto pendiente de confirmar. false si el MFA ya estaba activo.</summary>
        Task<bool> SetMfaSecretAsync(int cod_user, string encryptedSecret);
        /// <summary>Activa el MFA, guarda los hashes de los codigos de recuperacion y cierra las otras sesiones.</summary>
        Task<bool> EnableMfaAsync(int cod_user, long step, IEnumerable<string> recoveryHashes);
        /// <summary>Acepta el intervalo TOTP solo si es posterior al ultimo usado (anti reutilizacion).</summary>
        Task<bool> AcceptMfaStepAsync(int cod_user, long step);
        /// <summary>Gasta un codigo de recuperacion.</summary>
        Task<(bool used, int remaining)> UseRecoveryCodeAsync(int cod_user, string codeHash);
        /// <summary>Desactiva el MFA y cierra sus sesiones. 1 o -4 si no existe.</summary>
        Task<int> ResetMfaAsync(int cod_user);
    }
}