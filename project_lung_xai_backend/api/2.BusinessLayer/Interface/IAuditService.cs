using _3.DataLayer.Entities;

namespace _2.BusinessLayer.Interface
{
    public interface IAuditService
    {
        /// <summary>
        /// Registra un evento. NUNCA lanza excepciones: si falla, lo anota en el log del servidor
        /// y la operacion principal continua.
        /// actorId/actorUsername: solo cuando aun no hay token (login); si no, salen del IAuditContext.
        /// </summary>
        Task LogAsync(string category, string action, bool success,
                      string? entity = null, string? entityId = null, string? detail = null,
                      int? actorId = null, string? actorUsername = null);

        /// <summary>Consulta paginada. Lanza BusinessException si los filtros no son validos.</summary>
        Task<AuditPageEntities> ListAsync(AuditFilterEntities filter);
    }
}
