using _2.BusinessLayer.Interface;
using _2.BusinessLayer.Security;

using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using _3.DataLayer.Repositories;
using _4.Common.Constants;
using _4.Common.Exceptions;
using Microsoft.Extensions.Configuration;
using BCrypt.Net;

namespace _2.BusinessLayer.Services
{
    public class AuthBL : IAuthBL
    {
        private readonly IAuthDL _uniqueUserDL;
        private readonly JwtService _jwtService;
        private readonly IAuditService _audit;
        private readonly MfaSecretProtector _mfaProtector;
        private readonly string _mfaIssuer;

        // Bloqueo por intentos fallidos (appsettings: Lockout:MaxAttempts y Lockout:Minutes)
        private readonly int _maxAttempts;
        private readonly int _lockMinutes;

        public AuthBL(IAuthDL uniqueUserDL, JwtService jwtService, IAuditService audit, IConfiguration configuration,
                      MfaSecretProtector mfaProtector)
        {
            _mfaProtector = mfaProtector;
            _mfaIssuer = string.IsNullOrWhiteSpace(configuration["Mfa:Issuer"]) ? "Lung XAI" : configuration["Mfa:Issuer"]!;
            _uniqueUserDL = uniqueUserDL;
            _jwtService = jwtService;
            _audit = audit;
            _maxAttempts = Math.Max(1, int.TryParse(configuration["Lockout:MaxAttempts"], out var max) ? max : 5);
            _lockMinutes = Math.Max(1, int.TryParse(configuration["Lockout:Minutes"], out var min) ? min : 15);
        }



        // Se usa en "olvide mi contrasena": un usuario inactivo no recibe el correo
        public async Task<AuthEntities?> LoginAsync(string username)
        {
            var user = await _uniqueUserDL.GetAllWhereAsync(username);
            return user != null && user.state == UserStates.Activo ? user : null;
        }

        public async Task<AuthEntities?> GetByIdAsync(int cod_user)
        {
            var user = await _uniqueUserDL.GetByIdAsync(cod_user);
            return user;
        }

        public string GenerateToken(AuthEntities user)
        {
            return _jwtService.GenerateToken(user);
        }

        public async Task<AuthEntities?> LoginAsync(string username, string password)
        {
            var user = await _uniqueUserDL.GetAllWhereAsync(username);

            // Auditoria: el motivo real del fallo queda registrado, pero al cliente
            // siempre se le responde el mismo mensaje generico.
            if (user == null)
            {
                await _audit.LogAsync(AuditCategories.Acceso, AuditActions.LoginFallido, false,
                    detail: "Usuario o correo no registrado", actorUsername: username);
                return null;
            }

            // Cuenta bloqueada: ni siquiera se comprueba la contrasena (asi no se puede seguir probando)
            if (user.is_locked)
            {
                await _audit.LogAsync(AuditCategories.Acceso, AuditActions.LoginFallido, false,
                    detail: "Intento con la cuenta bloqueada", actorId: user.cod_user, actorUsername: user.username);
                throw new AccountLockedException(MinutesLeft(user.lock_seconds_left));
            }

            bool valido = BCrypt.Net.BCrypt.Verify(
                password,
                user.password_hash);

            if (!valido)
            {
                var (attempts, locked) = await _uniqueUserDL.RegisterLoginFailureAsync(user.cod_user, _maxAttempts, _lockMinutes);

                if (locked)
                {
                    await _audit.LogAsync(AuditCategories.Acceso, AuditActions.CuentaBloqueada, false,
                        "UNIQUE_USER", user.cod_user.ToString(),
                        $"{_maxAttempts} contraseñas incorrectas seguidas · bloqueada {_lockMinutes} minutos",
                        actorId: user.cod_user, actorUsername: user.username);
                    throw new AccountLockedException(_lockMinutes);
                }

                await _audit.LogAsync(AuditCategories.Acceso, AuditActions.LoginFallido, false,
                    detail: $"Contraseña incorrecta · intento {attempts} de {_maxAttempts}",
                    actorId: user.cod_user, actorUsername: user.username);
                return null;
            }

            // Usuario desactivado por el administrador: no puede iniciar sesion.
            // Se devuelve el mismo mensaje generico que con una contrasena incorrecta.
            if (user.state != UserStates.Activo)
            {
                await _audit.LogAsync(AuditCategories.Acceso, AuditActions.LoginFallido, false,
                    detail: "Usuario inactivo", actorId: user.cod_user, actorUsername: user.username);
                return null;
            }

            // Con MFA la contrasena sola no basta: la sesion se entrega en VerifyMfaAsync.
            // Los intentos fallidos NO se limpian aqui, para que los codigos erroneos sigan sumando al bloqueo.
            if (user.mfa_enabled) return user;

            await _uniqueUserDL.RegisterLoginSuccessAsync(user.cod_user);
            await _audit.LogAsync(AuditCategories.Acceso, AuditActions.LoginOk, true,
                actorId: user.cod_user, actorUsername: user.username);
            return user;
        }

        // ================================================================ verificacion en dos pasos

        public async Task<AuthEntities?> VerifyMfaAsync(int cod_user, int sessionVersion, string code)
        {
            var user = await _uniqueUserDL.GetByIdAsync(cod_user);

            // La contrasena cambio, cerraron sus sesiones o lo desactivaron mientras tanto
            if (user == null || user.state != UserStates.Activo || user.session_version != sessionVersion || !user.mfa_enabled)
                throw new BusinessException("La verificación expiró. Inicia sesión de nuevo.");

            if (user.is_locked)
            {
                await _audit.LogAsync(AuditCategories.Acceso, AuditActions.MfaFallido, false,
                    detail: "Intento con la cuenta bloqueada", actorId: user.cod_user, actorUsername: user.username);
                throw new AccountLockedException(MinutesLeft(user.lock_seconds_left));
            }

            code = (code ?? "").Trim();
            var isTotp = code.Replace(" ", "").Length == Totp.Digits && code.Replace(" ", "").All(char.IsAsciiDigit);
            bool ok;
            int? recoveryLeft = null;

            if (isTotp)
            {
                // Ademas de ser correcto, el intervalo no puede haberse usado antes (anti reutilizacion)
                ok = user.mfa_secret != null
                     && Totp.Verify(_mfaProtector.Unprotect(user.mfa_secret), code, DateTimeOffset.UtcNow, out var step)
                     && await _uniqueUserDL.AcceptMfaStepAsync(cod_user, step);
            }
            else
            {
                var (used, remaining) = await _uniqueUserDL.UseRecoveryCodeAsync(cod_user, HashRecoveryCode(code));
                ok = used;
                recoveryLeft = remaining;
            }

            if (!ok)
            {
                var (attempts, locked) = await _uniqueUserDL.RegisterLoginFailureAsync(cod_user, _maxAttempts, _lockMinutes);
                if (locked)
                {
                    await _audit.LogAsync(AuditCategories.Acceso, AuditActions.CuentaBloqueada, false,
                        "UNIQUE_USER", cod_user.ToString(),
                        $"{_maxAttempts} intentos fallidos seguidos (incluye códigos de verificación) · bloqueada {_lockMinutes} minutos",
                        actorId: cod_user, actorUsername: user.username);
                    throw new AccountLockedException(_lockMinutes);
                }
                await _audit.LogAsync(AuditCategories.Acceso, AuditActions.MfaFallido, false,
                    detail: $"{(isTotp ? "Código de verificación" : "Código de recuperación")} incorrecto · intento {attempts} de {_maxAttempts}",
                    actorId: cod_user, actorUsername: user.username);
                return null;
            }

            await _uniqueUserDL.RegisterLoginSuccessAsync(cod_user);
            if (recoveryLeft != null)
            {
                await _audit.LogAsync(AuditCategories.Acceso, AuditActions.MfaRecuperacionUsada, true,
                    "UNIQUE_USER", cod_user.ToString(), $"Le quedan {recoveryLeft} códigos de recuperación",
                    actorId: cod_user, actorUsername: user.username);
            }
            await _audit.LogAsync(AuditCategories.Acceso, AuditActions.LoginOk, true,
                detail: recoveryLeft != null ? "Con código de recuperación" : "Con verificación en dos pasos",
                actorId: cod_user, actorUsername: user.username);

            return await _uniqueUserDL.GetByIdAsync(cod_user);
        }

        public async Task<(string secret, string uri)> BeginMfaSetupAsync(int cod_user)
        {
            var user = await _uniqueUserDL.GetByIdAsync(cod_user)
                       ?? throw new BusinessException("El usuario no existe.");
            if (user.mfa_enabled)
                throw new BusinessException("La verificación en dos pasos ya está activada.");

            var secret = Totp.GenerateSecret();
            if (!await _uniqueUserDL.SetMfaSecretAsync(cod_user, _mfaProtector.Protect(secret)))
                throw new BusinessException("No se pudo iniciar la configuración. Inténtalo nuevamente.");

            return (Totp.Base32Encode(secret), Totp.BuildUri(_mfaIssuer, user.username, secret));
        }

        public async Task<(AuthEntities user, List<string> recoveryCodes)> EnableMfaAsync(int cod_user, string code)
        {
            var user = await _uniqueUserDL.GetByIdAsync(cod_user)
                       ?? throw new BusinessException("El usuario no existe.");
            if (user.mfa_enabled)
                throw new BusinessException("La verificación en dos pasos ya está activada.");
            if (user.mfa_secret == null)
                throw new BusinessException("Primero escanea el código QR.");

            if (!Totp.Verify(_mfaProtector.Unprotect(user.mfa_secret), code, DateTimeOffset.UtcNow, out var step))
            {
                await _audit.LogAsync(AuditCategories.Acceso, AuditActions.MfaActivado, false,
                    "UNIQUE_USER", cod_user.ToString(), "Código de confirmación incorrecto");
                throw new BusinessException("El código no es correcto. Revisa que la hora de tu celular sea automática e inténtalo de nuevo.");
            }

            var codes = Enumerable.Range(0, RecoveryCodeCount).Select(_ => NewRecoveryCode()).ToList();
            if (!await _uniqueUserDL.EnableMfaAsync(cod_user, step, codes.Select(HashRecoveryCode)))
                throw new BusinessException("No se pudo activar la verificación. Inténtalo nuevamente.");

            await _audit.LogAsync(AuditCategories.Acceso, AuditActions.MfaActivado, true,
                "UNIQUE_USER", cod_user.ToString(), $"App de autenticación · {RecoveryCodeCount} códigos de recuperación generados");

            return ((await _uniqueUserDL.GetByIdAsync(cod_user))!, codes);
        }

        // ----- codigos de recuperacion: 10 de un solo uso, formato XXXXX-XXXXX; solo se guarda el SHA-256

        private const int RecoveryCodeCount = 10;
        private const string RecoveryAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // sin 0/O ni 1/I

        private static string NewRecoveryCode()
        {
            var chars = Enumerable.Range(0, 10)
                .Select(_ => RecoveryAlphabet[System.Security.Cryptography.RandomNumberGenerator.GetInt32(RecoveryAlphabet.Length)])
                .ToArray();
            return $"{new string(chars, 0, 5)}-{new string(chars, 5, 5)}";
        }

        private static string HashRecoveryCode(string code)
        {
            var normalized = new string((code ?? "").Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
            return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(normalized)));
        }

        // Minutos restantes redondeados hacia arriba, sin pasar del maximo configurado
        private int MinutesLeft(int seconds) => Math.Clamp((int)Math.Ceiling(seconds / 60.0), 1, _lockMinutes);

        public async Task<AuthEntities> ChangePasswordAsync(int cod_user, string currentPassword, string newPassword)
        {
            var user = await _uniqueUserDL.GetByIdAsync(cod_user);
            if (user == null || user.state != UserStates.Activo)
                throw new BusinessException("El usuario no existe o está inactivo.");

            var reason = user.must_change_password ? "Cambio obligatorio en el primer ingreso" : "Cambio voluntario";

            if (!BCrypt.Net.BCrypt.Verify(currentPassword ?? "", user.password_hash))
            {
                await _audit.LogAsync(AuditCategories.Acceso, AuditActions.PasswordCambiada, false,
                    "UNIQUE_USER", cod_user.ToString(), $"{reason} · contraseña actual incorrecta");
                throw new BusinessException("La contraseña actual no es correcta.");
            }

            PasswordPolicy.Validate(newPassword);

            if (BCrypt.Net.BCrypt.Verify(newPassword, user.password_hash))
                throw new BusinessException("La nueva contraseña debe ser distinta de la actual.");

            // Tambien sube session_version: se cierran las demas sesiones abiertas
            var ok = await _uniqueUserDL.UpdatePasswordAsync(cod_user, BCrypt.Net.BCrypt.HashPassword(newPassword));
            if (!ok) throw new BusinessException("No se pudo actualizar la contraseña. Inténtalo nuevamente.");

            await _audit.LogAsync(AuditCategories.Acceso, AuditActions.PasswordCambiada, true,
                "UNIQUE_USER", cod_user.ToString(), reason);

            return (await _uniqueUserDL.GetByIdAsync(cod_user))!;
        }

        public async Task<bool> ResetPasswordAsync(int cod_user, string newPassword)
        {
            PasswordPolicy.Validate(newPassword);
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            return await _uniqueUserDL.UpdatePasswordAsync(cod_user, passwordHash);
        }
    }
}