using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;

namespace _2.BusinessLayer.Security
{
    /// <summary>
    /// Cifra el secreto TOTP antes de guardarlo (AES-256-GCM). Si alguien copia la base de datos,
    /// no puede generar codigos sin la clave Mfa:EncryptionKey (variable MFA__ENCRYPTIONKEY del .env).
    /// Formato guardado: base64(nonce[12] | tag[16] | cifrado).
    /// </summary>
    public class MfaSecretProtector
    {
        private readonly byte[] _key;

        public MfaSecretProtector(IConfiguration configuration)
        {
            var raw = configuration["Mfa:EncryptionKey"];
            byte[]? key = null;
            try { key = string.IsNullOrWhiteSpace(raw) ? null : Convert.FromBase64String(raw); } catch (FormatException) { }

            if (key == null || key.Length != 32)
                throw new InvalidOperationException(
                    "Falta Mfa:EncryptionKey (MFA__ENCRYPTIONKEY): debe ser una clave de 32 bytes en base64.");
            _key = key;
        }

        public string Protect(byte[] secret)
        {
            var nonce = RandomNumberGenerator.GetBytes(12);
            var tag = new byte[16];
            var cipher = new byte[secret.Length];
            using (var aes = new AesGcm(_key, 16)) aes.Encrypt(nonce, secret, cipher, tag);
            return Convert.ToBase64String([.. nonce, .. tag, .. cipher]);
        }

        public byte[] Unprotect(string stored)
        {
            var data = Convert.FromBase64String(stored);
            var secret = new byte[data.Length - 28];
            using (var aes = new AesGcm(_key, 16)) aes.Decrypt(data.AsSpan(0, 12), data.AsSpan(28), data.AsSpan(12, 16), secret);
            return secret;
        }
    }
}
