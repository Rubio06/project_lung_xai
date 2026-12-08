using _2.BusinessLayer.Interface;
using System.Security.Claims;

namespace _1.PresentationLayer.Security
{
    /// <summary>
    /// Implementacion de IAuditContext con los datos de la peticion HTTP actual.
    /// El usuario sale del token ya validado, nunca de datos que envie el cliente.
    /// Nota: dentro de Docker la IP es la del gateway de Docker; detras de un proxy
    /// habria que configurar ForwardedHeaders para obtener la IP real.
    /// </summary>
    public class HttpAuditContext : IAuditContext
    {
        private readonly IHttpContextAccessor _accessor;

        public HttpAuditContext(IHttpContextAccessor accessor)
        {
            _accessor = accessor;
        }

        private HttpContext? Http => _accessor.HttpContext;

        public int? UserId =>
            int.TryParse(Http?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

        public string? Username => Http?.User.FindFirstValue(ClaimTypes.Name);

        public string? IpAddress
        {
            get
            {
                var ip = Http?.Connection.RemoteIpAddress;
                if (ip == null) return null;
                return ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4().ToString() : ip.ToString();
            }
        }

        public string? UserAgent => Http?.Request.Headers.UserAgent.ToString();

        public string? Request => Http == null ? null : $"{Http.Request.Method} {Http.Request.Path}";
    }
}
