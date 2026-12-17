using _4.Common.Exceptions;
using _4.Common.Wrappers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Net.Mail;

namespace _1.PresentationLayer.Filters
{
    /// <summary>
    /// Traduce las excepciones de la capa de negocio a respuestas HTTP con ApiResponse.
    /// Los errores inesperados se registran en el log y al cliente solo le llega un mensaje
    /// generico (sin detalles internos ni de la base de datos).
    /// </summary>
    public class BusinessExceptionFilter : IExceptionFilter
    {
        private readonly ILogger<BusinessExceptionFilter> _logger;

        public BusinessExceptionFilter(ILogger<BusinessExceptionFilter> logger)
        {
            _logger = logger;
        }

        public void OnException(ExceptionContext context)
        {
            (int status, ApiResponse<object> body) = context.Exception switch
            {
                BusinessException ex => (StatusCodes.Status400BadRequest, new ApiResponse<object>(3, ex.Message)),
                ForbiddenException ex => (StatusCodes.Status403Forbidden, new ApiResponse<object>(2, ex.Message)),
                ConflictException ex => (StatusCodes.Status409Conflict, new ApiResponse<object>(2, ex.Message)),
                NotFoundException ex => (StatusCodes.Status404NotFound, new ApiResponse<object>(2, ex.Message)),
                SmtpException => (StatusCodes.Status502BadGateway,
                    new ApiResponse<object>(0, "No se pudo enviar el correo. Revisa la configuración SMTP del servidor.")),
                _ => (StatusCodes.Status500InternalServerError,
                    new ApiResponse<object>(0, "Ocurrió un error inesperado. Inténtalo nuevamente.")),
            };

            if (status >= 500)
                _logger.LogError(context.Exception, "Error en {Path}", context.HttpContext.Request.Path);

            context.Result = new ObjectResult(body) { StatusCode = status };
            context.ExceptionHandled = true;
        }
    }
}
