using _2.BusinessLayer.Interface;
using _2.BusinessLayer.Service;

using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using _3.DataLayer.Repositories;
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



        public async Task<AuthEntities?> LoginAsync(string username)
        {
            var users = await _uniqueUserDL.GetAllWhereAsync(username);
            return users;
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

            return user;
        }

        public async Task<bool> ResetPasswordAsync(int cod_user, string newPassword)
        {
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            return await _uniqueUserDL.UpdatePasswordAsync(cod_user, passwordHash);
        }
    }
}