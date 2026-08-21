using _2.BusinessLayer.Interface;
using _2.BusinessLayer.Service;
using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using _3.DataLayer.Repositories;
using BCrypt.Net;

namespace _2.BusinessLayer.Services
{
    public class HomeBL : IHomeBL   // 👈 esto es lo que probablemente falta
    {
        private readonly IHomeDL _homeDL;

        public HomeBL(IHomeDL homeDL)
        {
            _homeDL = homeDL;
        }



        public async Task<List<Routes>> RoutesAsync(int cod_role)
        {
            var users = await _homeDL.GetAllWhereAsync(cod_role);
            return users;
        }

    }
}