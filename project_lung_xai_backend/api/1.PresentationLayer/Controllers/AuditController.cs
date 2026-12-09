using _1.PresentationLayer.DTOs;
using _1.PresentationLayer.Filters;
using _2.BusinessLayer.Interface;
using _3.DataLayer.Entities;
using _4.Common.Constants;
using _4.Common.Wappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace _1.PresentationLayer.Controllers
{
    /// <summary>
    /// Consulta de la auditoria. Solo lectura y solo para administradores activos.
    /// No hay endpoints para modificar o borrar eventos (la tabla ademas lo impide).
    /// </summary>
    [Route("system/audit")]
    [ApiController]
    [Authorize(Policy = Policies.AdministradorActivo)]
    [TypeFilter(typeof(BusinessExceptionFilter))]
    public class AuditController : ControllerBase
    {
        private readonly IAuditService _auditService;

        public AuditController(IAuditService auditService)
        {
            _auditService = auditService;
        }

        [HttpGet]
        public async Task<IActionResult> List([FromQuery] AuditQueryDto query)
        {
            var result = await _auditService.ListAsync(new AuditFilterEntities
            {
                date_from = query.date_from,
                date_to = query.date_to,
                search = query.search,
                category = query.category,
                action = query.action,
                success = query.success,
                page = query.page,
                page_size = query.page_size,
            });

            return Ok(new ApiResponse<object>(1, "Auditoría obtenida", result));
        }
    }
}
