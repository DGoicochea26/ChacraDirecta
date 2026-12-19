using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ChacraDirecta.Web.Filters;


public class AjaxExceptionFilter : IExceptionFilter
{
    private readonly ILogger<AjaxExceptionFilter> _logger;
    public AjaxExceptionFilter(ILogger<AjaxExceptionFilter> logger) => _logger = logger;

    public void OnException(ExceptionContext context)
    {
        if (context.HttpContext.Request.Headers["X-Requested-With"] != "XMLHttpRequest") return;

        _logger.LogError(context.Exception, "Error no controlado en {Path}", context.HttpContext.Request.Path);

        var forbidden = context.Exception is UnauthorizedAccessException;
        context.Result = new JsonResult(new
        {
            ok = false,
            message = forbidden ? "No tienes permiso para realizar esta operación."
                                : "Ocurrió un error inesperado. Intenta nuevamente."
        })
        { StatusCode = forbidden ? StatusCodes.Status403Forbidden : StatusCodes.Status500InternalServerError };
        context.ExceptionHandled = true;
    }
}
