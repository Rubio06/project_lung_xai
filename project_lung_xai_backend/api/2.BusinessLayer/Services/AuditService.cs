using _2.BusinessLayer.Interface;
using _3.DataLayer.Entities;
using _3.DataLayer.Interface;
using _4.Common.Constants;
using _4.Common.Exceptions;
using Microsoft.Extensions.Logging;

namespace _2.BusinessLayer.Services
{
    public class AuditService : IAuditService
    {
        private static readonly HashSet<string> Categories = new() { AuditCategories.Acceso, AuditCategories.Usuarios, AuditCategories.Permisos, AuditCategories.Pacientes };

        private static readonly HashSet<string> Actions = new()
        {
            AuditActions.LoginOk, AuditActions.LoginFallido, AuditActions.Logout,
            AuditActions.RecuperacionSolicitada, AuditActions.PasswordRestablecida, AuditActions.PasswordCambiada, AuditActions.AccesoDenegado,
            AuditActions.MfaActivado, AuditActions.MfaFallido, AuditActions.MfaRecuperacionUsada, AuditActions.MfaRestablecido,
            AuditActions.UsuarioCreado, AuditActions.UsuarioEditado, AuditActions.UsuarioActivado,
            AuditActions.UsuarioDesactivado, AuditActions.EnlacePasswordEnviado, AuditActions.SesionesCerradas,
            AuditActions.CuentaBloqueada, AuditActions.UsuarioDesbloqueado, AuditActions.PermisosActualizados,
            AuditActions.RolCreado, AuditActions.RolEditado, AuditActions.RolActivado, AuditActions.RolDesactivado,
            AuditActions.PacienteCreado, AuditActions.PacienteEditado, AuditActions.PacienteActivado,
            AuditActions.PacienteDesactivado, AuditActions.PacienteFactores,
        };

        private const int MaxPageSize = 100;
        private const int MaxRangeDays = 366;

        private readonly IAuditDL _auditDL;
        private readonly IAuditContext _context;
        private readonly ILogger<AuditService> _logger;

        public AuditService(IAuditDL auditDL, IAuditContext context, ILogger<AuditService> logger)
        {
            _auditDL = auditDL;
            _context = context;
            _logger = logger;
        }

        public async Task LogAsync(string category, string action, bool success,
                                   string? entity = null, string? entityId = null, string? detail = null,
                                   int? actorId = null, string? actorUsername = null)
        {
            try
            {
                await _auditDL.InsertAsync(new AuditInsertEntities
                {
                    cod_user = actorId ?? _context.UserId,
                    username = actorUsername ?? _context.Username,
                    category = category,
                    action = action,
                    entity = entity,
                    entity_id = entityId,
                    success = success,
                    ip_address = _context.IpAddress,
                    user_agent = _context.UserAgent,
                    detail = detail,
                });
            }
            catch (Exception ex)
            {
                // La auditoria no debe romper el login ni las demas operaciones
                _logger.LogError(ex, "No se pudo registrar el evento de auditoria {Action}", action);
            }
        }

        public Task<AuditPageEntities> ListAsync(AuditFilterEntities filter)
        {
            filter.page = Math.Max(1, filter.page);
            filter.page_size = Math.Clamp(filter.page_size, 1, MaxPageSize);
            filter.search = string.IsNullOrWhiteSpace(filter.search) ? null : filter.search.Trim();
            filter.category = string.IsNullOrWhiteSpace(filter.category) ? null : filter.category.Trim().ToUpperInvariant();
            filter.action = string.IsNullOrWhiteSpace(filter.action) ? null : filter.action.Trim().ToUpperInvariant();

            if (filter.search is { Length: > 100 })
                throw new BusinessException("La búsqueda es demasiado larga.");

            if (filter.category != null && !Categories.Contains(filter.category))
                throw new BusinessException("La categoría no es válida.");

            if (filter.action != null && !Actions.Contains(filter.action))
                throw new BusinessException("La acción no es válida.");

            if (filter.date_from.HasValue && filter.date_to.HasValue)
            {
                if (filter.date_from > filter.date_to)
                    throw new BusinessException("La fecha inicial no puede ser mayor que la final.");

                if ((filter.date_to.Value - filter.date_from.Value).TotalDays > MaxRangeDays)
                    throw new BusinessException("El rango de fechas no puede superar un año.");
            }

            // "Hasta" incluye todo ese dia: se consulta hasta el inicio del dia siguiente
            if (filter.date_to.HasValue)
                filter.date_to = filter.date_to.Value.Date.AddDays(1);

            if (filter.date_from.HasValue)
                filter.date_from = filter.date_from.Value.Date;

            return _auditDL.ListAsync(filter);
        }
    }
}
