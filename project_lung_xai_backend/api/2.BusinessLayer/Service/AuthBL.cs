using _2.BusinessLayer.Interface;
using _2.BusinessLayer.Service;

using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using _3.DataLayer.Repositories;
using _4.Common.Constants;
using BCrypt.Net;

namespace _2.BusinessLayer.Services
{
    public class AuthBL : IAuthBL
    {
        private readonly IAuthDL _uniqueUserDL;
        private readonly JwtBL _jwtService;

        public AuthBL(IAuthDL uniqueUserDL, JwtBL jwtService)
        {
            _uniqueUserDL = uniqueUserDL;
            
            _jwtService = jwtService;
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

            if (user == null)
                return null;

            bool valido = BCrypt.Net.BCrypt.Verify(
                password,
                user.password_hash);

            if (!valido)
                return null;

            // Usuario desactivado por el administrador: no puede iniciar sesion.
            // Se devuelve el mismo mensaje generico que con una contrasena incorrecta.
            if (user.state != UserStates.Activo)
                return null;

            return user;
        }

        public async Task<bool> ResetPasswordAsync(int cod_user, string newPassword)
        {
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            return await _uniqueUserDL.UpdatePasswordAsync(cod_user, passwordHash);
        }
    }
}