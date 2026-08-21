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
    public interface IUniqueUserBL
    {
        Task<UniqueUser?> LoginAsync(string username);
        string GenerateToken(UniqueUser user);

        Task<UniqueUser?> LoginAsync(string username, string password);
        Task<UniqueUser> GetByIdAsync(int cod_user);
    }
}

