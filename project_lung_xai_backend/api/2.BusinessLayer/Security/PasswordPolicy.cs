using _4.Common.Exceptions;

namespace _2.BusinessLayer.Security
{
    /// <summary>
    /// Politica de contrasenas UNICA del sistema: crear usuario, restablecer con el enlace
    /// y cambio de contrasena (obligatorio o voluntario). El frontend aplica la misma.
    /// </summary>
    public static class PasswordPolicy
    {
        public const int MinLength = 8;

        /// <summary>Devuelve el motivo si la contrasena no cumple la politica, o null si es valida.</summary>
        public static string? GetError(string? password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < MinLength)
                return $"La contraseña debe tener al menos {MinLength} caracteres.";

            // BCrypt solo usa los primeros 72 bytes
            if (System.Text.Encoding.UTF8.GetByteCount(password) > 72)
                return "La contraseña es demasiado larga (máximo 72 caracteres).";

            if (!password.Any(char.IsUpper) || !password.Any(char.IsLower) || !password.Any(char.IsDigit))
                return "La contraseña debe incluir al menos una mayúscula, una minúscula y un número.";

            return null;
        }

        /// <summary>Lanza BusinessException si la contrasena no cumple la politica.</summary>
        public static void Validate(string? password)
        {
            var error = GetError(password);
            if (error != null) throw new BusinessException(error);
        }
    }
}
