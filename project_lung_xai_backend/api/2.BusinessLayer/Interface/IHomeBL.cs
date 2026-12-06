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
    public interface IHomeBL
    {
        Task<List<RoutesEntities>> RoutesAsync(int cod_role);
    }
}

