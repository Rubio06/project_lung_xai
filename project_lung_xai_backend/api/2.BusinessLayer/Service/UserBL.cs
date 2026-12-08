using _2.BusinessLayer.Interface;
using _2.BusinessLayer.Service;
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
        private readonly JwtBL _jwtBL;
        private readonly IEmailService _emailService;
        private readonly IConfiguration _configuration;

        public UserBL(IUserDL userDL, IAuthDL authDL, JwtBL jwtBL, IEmailService emailService, IConfiguration configuration)
        {
            _userDL = userDL;
            _authDL = authDL;
            _jwtBL = jwtBL;
            _emailService = emailService;
            _configuration = configuration;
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
            ValidatePassword(password);

            // La contrasena nunca se guarda en texto plano
            user.password_hash = BCrypt.Net.BCrypt.HashPassword(password);

            var result = await _userDL.InsertAsync(user);
            ThrowIfError(result);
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

            ThrowIfError(await _userDL.UpdateAsync(user));
        }

        public async Task ChangeStateAsync(int cod_user, bool active, int currentUserId)
        {
            if (cod_user == currentUserId && !active)
                throw new BusinessException("No puedes desactivar tu propio usuario.");

            var state = active ? UserStates.Activo : UserStates.Inactivo;
            ThrowIfError(await _userDL.UpdateStateAsync(cod_user, state));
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

            await _emailService.SendPasswordResetEmailAsync(user.email, displayName, resetLink);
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
        private static void ValidatePassword(string? password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 8)
                throw new BusinessException("La contraseña debe tener al menos 8 caracteres.");

            if (System.Text.Encoding.UTF8.GetByteCount(password) > 72)
                throw new BusinessException("La contraseña es demasiado larga (máximo 72 caracteres).");

            if (!password.Any(char.IsUpper) || !password.Any(char.IsLower) || !password.Any(char.IsDigit))
                throw new BusinessException("La contraseña debe incluir al menos una mayúscula, una minúscula y un número.");
        }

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
