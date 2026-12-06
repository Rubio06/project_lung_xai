using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace _3.DataLayer.Entities
{
    public class RoutesEntities
    {
        public int? cod_route { get; set; }
        public string route_name { get; set; }
        public string route_path { get; set; }
        public string description { get; set; }
        public int? cod_route_parent { get; set; }
        public string icon_name { get; set; }

    }
}
