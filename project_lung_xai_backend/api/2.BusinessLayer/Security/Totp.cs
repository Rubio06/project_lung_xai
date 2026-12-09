using System.Security.Cryptography;
using System.Text;

namespace _2.BusinessLayer.Security
{
    /// <summary>
    /// Codigos de un solo uso basados en tiempo (TOTP, RFC 6238): 6 digitos, intervalos de 30 s,
    /// HMAC-SHA1. Es el formato de Google Authenticator, Microsoft Authenticator, Authy, etc.
    /// </summary>
    public static class Totp
    {
        public const int Digits = 6;
        public const int PeriodSeconds = 30;
        private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

        /// <summary>Secreto aleatorio de 160 bits (el tamano recomendado para HMAC-SHA1).</summary>
        public static byte[] GenerateSecret() => RandomNumberGenerator.GetBytes(20);

        public static long CurrentStep(DateTimeOffset now) => now.ToUnixTimeSeconds() / PeriodSeconds;

        public static string ComputeCode(byte[] secret, long step)
        {
            var counter = BitConverter.GetBytes(step);
            if (BitConverter.IsLittleEndian) Array.Reverse(counter);

            using var hmac = new HMACSHA1(secret);
            var hash = hmac.ComputeHash(counter);

            // Truncamiento dinamico (RFC 4226, 5.3)
            var offset = hash[^1] & 0x0F;
            var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
            return (binary % 1_000_000).ToString("D6");
        }

        /// <summary>
        /// Comprueba el codigo en el intervalo actual y uno antes/despues (tolera 30 s de desfase de reloj).
        /// Devuelve el intervalo que coincidio, para no aceptar el mismo codigo dos veces.
        /// </summary>
        public static bool Verify(byte[] secret, string? code, DateTimeOffset now, out long matchedStep)
        {
            matchedStep = 0;
            code = (code ?? "").Replace(" ", "");
            if (code.Length != Digits || !code.All(char.IsAsciiDigit)) return false;

            var current = CurrentStep(now);
            for (var delta = -1; delta <= 1; delta++)
            {
                var expected = ComputeCode(secret, current + delta);
                if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expected), Encoding.ASCII.GetBytes(code)))
                {
                    matchedStep = current + delta;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Enlace que se muestra como QR para dar de alta la cuenta en la app.</summary>
        public static string BuildUri(string issuer, string account, byte[] secret) =>
            $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(account)}" +
            $"?secret={Base32Encode(secret)}&issuer={Uri.EscapeDataString(issuer)}&algorithm=SHA1&digits={Digits}&period={PeriodSeconds}";

        public static string Base32Encode(byte[] data)
        {
            var sb = new StringBuilder((data.Length * 8 + 4) / 5);
            int buffer = 0, bits = 0;
            foreach (var b in data)
            {
                buffer = (buffer << 8) | b;
                bits += 8;
                while (bits >= 5)
                {
                    sb.Append(Base32Alphabet[(buffer >> (bits - 5)) & 31]);
                    bits -= 5;
                }
            }
            if (bits > 0) sb.Append(Base32Alphabet[(buffer << (5 - bits)) & 31]);
            return sb.ToString();
        }
    }
}
