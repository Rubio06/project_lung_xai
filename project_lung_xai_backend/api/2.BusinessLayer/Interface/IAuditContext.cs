namespace _2.BusinessLayer.Interface
{
    /// <summary>
    /// Datos de la peticion actual para la auditoria (quien, desde donde).
    /// Lo implementa 1.PresentationLayer (Security/HttpAuditContext.cs) a partir del HttpContext,
    /// asi la capa de negocio no depende de ASP.NET.
    /// </summary>
    public interface IAuditContext
    {
        int? UserId { get; }
        string? Username { get; }
        string? IpAddress { get; }
        string? UserAgent { get; }
        /// <summary>Metodo y ruta, ej. "GET /system/users"</summary>
        string? Request { get; }
    }
}
