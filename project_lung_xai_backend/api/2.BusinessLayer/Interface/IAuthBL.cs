using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using _3.DataLayer.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _2.BusinessLayer.Interface
{
    public interface IAuthBL
    {
        Task<AuthEntities?> LoginAsync(string username);
        string GenerateToken(AuthEntities user);

        Task<AuthEntities?> LoginAsync(string username, string password);
        Task<AuthEntities?> GetByIdAsync(int cod_user);
        Task<bool> ResetPasswordAsync(int cod_user, string newPassword);
    }
}

