using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _3.DataLayer.Entities
{
    public class UniqueUser
    {
        public int cod_user { get; set; }
        public string username { get; set; }
        public int cod_role { get; set; }
        public string name { get; set; }
        public string first_name { get; set; }
        public string state { get; set; }

        public string password_hash { get; set; }
        public string name_role { get; set; }

    }
}
