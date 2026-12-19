using ChacraDirecta.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Web.Controllers;


public abstract class AppController : Controller
{
    protected IActionResult JsonOk(string message, int? id = null) =>
        new JsonResult(new { ok = true, message, id });

    protected IActionResult JsonFail(string message, int status = StatusCodes.Status400BadRequest) =>
        new JsonResult(new { ok = false, message }) { StatusCode = status };

    protected IActionResult NotFoundJson() =>
        JsonFail("El registro solicitado no existe o no tienes acceso a él.", StatusCodes.Status404NotFound);

    
    protected IActionResult Invalid()
    {
        var errors = new Dictionary<string, string>();
        foreach (var (key, entry) in ModelState)
        {
            if (entry.Errors.Count == 0) continue;
            var name = string.IsNullOrEmpty(key) ? "_" : char.ToLowerInvariant(key[0]) + key[1..];
            errors[name] = entry.Errors[0].ErrorMessage;
        }
        return new JsonResult(new { ok = false, message = "Revisa los campos marcados.", errors })
        { StatusCode = StatusCodes.Status400BadRequest };
    }

    protected IActionResult FromResult(ServiceResult r) => r.Ok ? JsonOk(r.Message, r.Id) : JsonFail(r.Message, StatusCodes.Status409Conflict);
}
