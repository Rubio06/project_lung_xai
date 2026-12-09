using _2.BusinessLayer.Interface;
using _2.BusinessLayer.Security;
using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using _4.Common.Constants;
using _4.Common.Exceptions;
using Microsoft.Extensions.Configuration;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace _2.BusinessLayer.Services
{
    public class UserBL : IUserBL
    {
        // Minutos de validez del enlace para elegir contrasena
        private const int ResetLinkMinutes = 30;

        // 4-50 caracteres: letras, numeros, punto, guion y guion bajo
        private static readonly Regex UsernameRegex = new(@"^[a-zA-Z0-9._-]{4,50}$", RegexOptions.Compiled);

        private readonly IUserDL _userDL;
        private readonly IAuthDL _authDL;
        private readonly JwtService _jwtBL;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;
        private readonly IAuditService _audit;

        // Tabla afectada, para AUDIT_LOG.entity
        private const string Entity = "UNIQUE_USER";

        public UserBL(IUserDL userDL, IAuthDL authDL, JwtService jwtBL, IEmailService emailService,
                      IConfiguration configuration, IAuditService audit)
        {
            _userDL = userDL;
            _authDL = authDL;
            _jwtBL = jwtBL;
            _emailService = emailService;
            _configuration = configuration;
            _audit = audit;
        }

        public Task<List<UserEntities>> GetAllAsync() => _userDL.GetAllAsync();

        public Task<List<RoleEntities>> GetRolesAsync() => _userDL.GetRolesAsync();

        public async Task<int> CreateAsync(string username, string name, string first_name, string email,
                                           string password, int cod_role)
        {
            var user = new UserSaveEntities
            {
                username = (username ?? string.Empty).Trim(),
                name = NormalizeText(name),
                first_name = NormalizeText(first_name),
                email = NormalizeEmail(email),
                cod_role = cod_role,
            };

            if (!UsernameRegex.IsMatch(user.username))
                throw new BusinessException("El usuario debe tener entre 4 y 50 caracteres: letras, números, punto, guion o guion bajo.");

            ValidatePersonalData(user.name, user.first_name, user.email);
            PasswordPolicy.Validate(password);

            // La contrasena nunca se guarda en texto plano
            user.password_hash = BCrypt.Net.BCrypt.HashPassword(password);

            var result = await _userDL.InsertAsync(user);
            ThrowIfError(result);

            var roleName = await RoleNameAsync(user.cod_role);
            await _audit.LogAsync(AuditCategories.Usuarios, AuditActions.UsuarioCreado, true, Entity, result.ToString(),
                $"Usuario {user.username} · {user.name} {user.first_name} · Rol {roleName}");
            return result;
        }

        public async Task UpdateAsync(int cod_user, string name, string first_name, string email, int cod_role,
                                      int currentUserId)
        {
            var user = new UserSaveEntities
            {
                cod_user = cod_user,
                name = NormalizeText(name),
                first_name = NormalizeText(first_name),
                email = NormalizeEmail(email),
                cod_role = cod_role,
            };

            ValidatePersonalData(user.name, user.first_name, user.email);

            // Un administrador no puede quitarse su propio rol: evita quedarse sin administradores
            if (cod_user == currentUserId && cod_role != Roles.AdministradorId)
                throw new BusinessException("No puedes cambiar tu propio rol de Administrador.");

            // Datos anteriores, para registrar que cambio
            var before = await _authDL.GetByIdAsync(cod_user);

            ThrowIfError(await _userDL.UpdateAsync(user));

            var changes = new List<string>();
            if (before != null)
            {
                if (before.name != user.name) changes.Add($"Nombre: {before.name} → {user.name}");
                if (before.first_name != user.first_name) changes.Add($"Apellidos: {before.first_name} → {user.first_name}");
                if (!string.Equals(before.email, user.email, StringComparison.OrdinalIgnoreCase))
                    changes.Add($"Correo: {before.email} → {user.email}");
                if (before.cod_role != user.cod_role)
                    changes.Add($"Rol: {before.name_role} → {await RoleNameAsync(user.cod_role)}");
            }

            var target = before?.username ?? $"#{cod_user}";
            await _audit.LogAsync(AuditCategories.Usuarios, AuditActions.UsuarioEditado, true, Entity, cod_user.ToString(),
                changes.Count == 0 ? $"Usuario {target} · sin cambios" : $"Usuario {target} · {string.Join("; ", changes)}");
        }

        public async Task ChangeStateAsync(int cod_user, bool active, int currentUserId)
        {
            // No se puede activar un usuario cuyo rol esta desactivado
            if (active)
            {
                var current = await _authDL.GetByIdAsync(cod_user);
                if (current != null && !(await _userDL.GetRolesAsync()).Any(r => r.cod_role == current.cod_role))
                    throw new BusinessException("El rol de este usuario está desactivado. Asígnale otro rol o activa el rol primero.");
            }

            if (cod_user == currentUserId && !active)
                throw new BusinessException("No puedes desactivar tu propio usuario.");

            var state = active ? UserStates.Activo : UserStates.Inactivo;
            ThrowIfError(await _userDL.UpdateStateAsync(cod_user, state));

            var target = (await _authDL.GetByIdAsync(cod_user))?.username ?? $"#{cod_user}";
            await _audit.LogAsync(AuditCategories.Usuarios,
                active ? AuditActions.UsuarioActivado : AuditActions.UsuarioDesactivado,
                true, Entity, cod_user.ToString(), $"Usuario {target}");
        }

        public async Task SendPasswordResetAsync(int cod_user)
        {
            var user = await _authDL.GetByIdAsync(cod_user)
                ?? throw new NotFoundException("El usuario no existe.");

            if (user.state != UserStates.Activo)
                throw new BusinessException("El usuario está inactivo. Actívalo antes de enviarle el enlace.");

            if (string.IsNullOrWhiteSpace(user.email))
                throw new BusinessException("El usuario no tiene correo electrónico registrado.");

            var token = _jwtBL.GeneratePasswordResetToken(user, ResetLinkMinutes);
            var frontendUrl = _configuration["FrontendUrl"] ?? "http://localhost:4200";
            var resetLink = $"{frontendUrl}/auth/reset-password?token={Uri.EscapeDataString(token)}";
            var displayName = !string.IsNullOrWhiteSpace(user.name) ? user.name : user.username;

            try
            {
                await _emailService.SendPasswordResetEmailAsync(user.email, displayName, resetLink);
            }
            catch
            {
                await _audit.LogAsync(AuditCategories.Usuarios, AuditActions.EnlacePasswordEnviado, false,
                    Entity, cod_user.ToString(), $"Usuario {user.username} · no se pudo enviar el correo");
                throw;
            }

            await _audit.LogAsync(AuditCategories.Usuarios, AuditActions.EnlacePasswordEnviado, true,
                Entity, cod_user.ToString(), $"Usuario {user.username}");
        }

        public async Task RevokeSessionsAsync(int cod_user, int currentUserId)
        {
            if (cod_user == currentUserId)
                throw new BusinessException("Para cerrar tu propia sesión usa la opción \"Cerrar sesión\" del menú.");

            ThrowIfError(await _authDL.RevokeSessionsAsync(cod_user));

            var target = (await _authDL.GetByIdAsync(cod_user))?.username ?? $"#{cod_user}";
            await _audit.LogAsync(AuditCategories.Usuarios, AuditActions.SesionesCerradas, true, Entity, cod_user.ToString(),
                $"Usuario {target} · se cerraron todas sus sesiones abiertas");
        }

        public async Task UnlockAsync(int cod_user)
        {
            ThrowIfError(await _authDL.UnlockAsync(cod_user));

            var target = (await _authDL.GetByIdAsync(cod_user))?.username ?? $"#{cod_user}";
            await _audit.LogAsync(AuditCategories.Usuarios, AuditActions.UsuarioDesbloqueado, true, Entity, cod_user.ToString(),
                $"Usuario {target}");
        }

        public async Task ResetMfaAsync(int cod_user, int currentUserId)
        {
            if (cod_user == currentUserId)
                throw new BusinessException("No puedes restablecer tu propia verificación en dos pasos: pídeselo a otro administrador.");

            var target = await _authDL.GetByIdAsync(cod_user);
            if (target != null && !target.mfa_enabled)
                throw new BusinessException("El usuario no tiene la verificación en dos pasos activada.");

            ThrowIfError(await _authDL.ResetMfaAsync(cod_user));

            await _audit.LogAsync(AuditCategories.Usuarios, AuditActions.MfaRestablecido, true, Entity, cod_user.ToString(),
                $"Usuario {target?.username ?? "#" + cod_user} · se desactivó su verificación en dos pasos y se cerraron sus sesiones" +
                (target?.mfa_required == true ? " · deberá configurarla de nuevo al ingresar" : ""));
        }

        private async Task<string> RoleNameAsync(int cod_role)
        {
            var roles = await _userDL.GetRolesAsync();
            return roles.FirstOrDefault(r => r.cod_role == cod_role)?.name ?? $"#{cod_role}";
        }

        // ----------------------------------------------------------------- validaciones

        private static string NormalizeText(string? value) =>
            Regex.Replace((value ?? string.Empty).Trim(), @"\s+", " ");

        private static string NormalizeEmail(string? value) =>
            (value ?? string.Empty).Trim().ToLowerInvariant();

        private static void ValidatePersonalData(string name, string first_name, string email)
        {
            if (name.Length is < 2 or > 100)
                throw new BusinessException("El nombre debe tener entre 2 y 100 caracteres.");

            if (first_name.Length is < 2 or > 150)
                throw new BusinessException("Los apellidos deben tener entre 2 y 150 caracteres.");

            if (email.Length > 150 || !IsValidEmail(email))
                throw new BusinessException("El correo electrónico no es válido.");
        }

        private static bool IsValidEmail(string email)
        {
            if (!MailAddress.TryCreate(email, out var address))
                return false;

            // Rechaza formatos como "Nombre <a@b.com>" y exige dominio con punto
            return address.Address == email && address.Host.Contains('.');
        }

        /// <summary>Minimo 8 caracteres con mayuscula, minuscula y numero. BCrypt solo usa 72 bytes.</summary>
        /// <summary>Convierte los codigos de los SP en excepciones de negocio.</summary>
        private static void ThrowIfError(int result)
        {
            switch (result)
            {
                case UserDbResult.UsernameExiste:
                    throw new ConflictException("El nombre de usuario ya está registrado.");
                case UserDbResult.EmailExiste:
                    throw new ConflictException("El correo electrónico ya está registrado.");
                case UserDbResult.Duplicado:
                    throw new ConflictException("El nombre de usuario o el correo electrónico ya están registrados.");
                case UserDbResult.RolInvalido:
                    throw new BusinessException("El rol seleccionado no existe o está inactivo.");
                case UserDbResult.UsuarioNoExiste:
                    throw new NotFoundException("El usuario no existe.");
                case <= 0:
                    throw new InvalidOperationException($"Resultado inesperado de la base de datos: {result}");
            }
        }
    }
}
