using _3.DataLayer.Entities;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using _2.BusinessLayer.Service;
using Microsoft.Extensions.Configuration;
using _4.Common.Constants;

namespace _2.BusinessLayer.Service
{
    public class JwtBL
    {
        private readonly IConfiguration _configuration;

        public JwtBL(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public string GenerateToken(AuthEntities user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.cod_user.ToString()),
                new Claim(ClaimTypes.Name, user.username),
                new Claim(ClaimTypes.Role, user.cod_role.ToString()),
                // Version de sesion: si el administrador cierra las sesiones, deja de coincidir
                new Claim(SessionClaims.Version, user.session_version.ToString())
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var expireMinutes = double.Parse(_configuration["Jwt:ExpireMinutes"]!);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(expireMinutes),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        // ----- Paso intermedio del login con MFA -----
        // Audiencia propia: este token solo sirve para enviar el codigo de 6 digitos, no como sesion.
        private string MfaAudience => $"{_configuration["Jwt:Audience"]}_mfa";
        public const int MfaTokenMinutes = 5;

        public string GenerateMfaToken(AuthEntities user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.cod_user.ToString()),
                new Claim(SessionClaims.Version, user.session_version.ToString()),
                new Claim("purpose", "mfa")
            };
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: MfaAudience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(MfaTokenMinutes),
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        /// <summary>Devuelve (cod_user, session_version) si el token del paso MFA es valido y no expiro.</summary>
        public (int codUser, int sessionVersion)? ValidateMfaToken(string? token)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;
            var parameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _configuration["Jwt:Issuer"],
                ValidateAudience = true,
                ValidAudience = MfaAudience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!))
            };
            try
            {
                var principal = new JwtSecurityTokenHandler { MapInboundClaims = true }.ValidateToken(token, parameters, out _);
                if (principal.FindFirst("purpose")?.Value != "mfa") return null;
                if (!int.TryParse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var codUser)) return null;
                if (!int.TryParse(principal.FindFirst(SessionClaims.Version)?.Value, out var sv)) return null;
                return (codUser, sv);
            }
            catch
            {
                return null;
            }
        }

        // Audiencia distinta para que un token de recuperación no sirva como token de sesión
        private string ResetAudience => $"{_configuration["Jwt:Audience"]}_password_reset";

        public string GeneratePasswordResetToken(AuthEntities user, int expireMinutes)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.cod_user.ToString()),
                // Version de sesion: el enlace deja de valer en cuanto se usa (la version sube)
                new Claim(SessionClaims.Version, user.session_version.ToString()),
                new Claim("purpose", "password_reset")
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: ResetAudience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(expireMinutes),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public ClaimsPrincipal? ValidatePasswordResetToken(string token)
        {
            var parameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _configuration["Jwt:Issuer"],
                ValidateAudience = true,
                ValidAudience = ResetAudience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!))
            };

            try
            {
                var handler = new JwtSecurityTokenHandler { MapInboundClaims = true };
                var principal = handler.ValidateToken(token, parameters, out _);

                return principal.FindFirst("purpose")?.Value == "password_reset"
                    ? principal
                    : null;
            }
            catch
            {
                return null;
            }
        }
    }
}
