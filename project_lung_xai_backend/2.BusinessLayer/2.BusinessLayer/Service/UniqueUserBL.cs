using _2.BusinessLayer.Interface;
using _2.BusinessLayer.Service;

using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using _3.DataLayer.Repositories;
using BCrypt.Net;

namespace _2.BusinessLayer.Services
{
    public class UniqueUserBL : IUniqueUserBL   // 👈 esto es lo que probablemente falta
    {
        private readonly IUniqueUserDL _uniqueUserDL;
        private readonly JwtBL _jwtService;

        public UniqueUserBL(IUniqueUserDL uniqueUserDL, JwtBL jwtService)
        {
            _uniqueUserDL = uniqueUserDL;
            
            _jwtService = jwtService;
        }



        public async Task<UniqueUser?> LoginAsync(string username)
        {
            var users = await _uniqueUserDL.GetAllWhereAsync(username);
            return users;
        }

        public async Task<UniqueUser?> GetByIdAsync(int cod_user)
        {
            var user = await _uniqueUserDL.GetByIdAsync(cod_user);
            return user;
        }

        public string GenerateToken(UniqueUser user)
        {
            return _jwtService.GenerateToken(user);
        }

        public async Task<UniqueUser?> LoginAsync(string username, string password)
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
    }
}