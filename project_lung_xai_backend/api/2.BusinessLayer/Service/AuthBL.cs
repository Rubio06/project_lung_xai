using _2.BusinessLayer.Interface;
using _2.BusinessLayer.Service;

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
        private readonly JwtBL _jwtService;
        private readonly IAuditService _audit;

        // Bloqueo por intentos fallidos (appsettings: Lockout:MaxAttempts y Lockout:Minutes)
        private readonly int _maxAttempts;
        private readonly int _lockMinutes;

        public AuthBL(IAuthDL uniqueUserDL, JwtBL jwtService, IAuditService audit, IConfiguration configuration)
        {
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

            await _uniqueUserDL.RegisterLoginSuccessAsync(user.cod_user);
            await _audit.LogAsync(AuditCategories.Acceso, AuditActions.LoginOk, true,
                actorId: user.cod_user, actorUsername: user.username);
            return user;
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