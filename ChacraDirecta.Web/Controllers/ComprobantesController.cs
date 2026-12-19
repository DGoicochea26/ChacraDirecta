using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Web.Controllers;


[Authorize(Roles = Roles.Cliente + "," + Roles.Administrador)]
public class ComprobantesController : Controller
{
    private readonly IComprobanteService _svc;
    public ComprobantesController(IComprobanteService svc) => _svc = svc;

    [HttpGet]
    public async Task<IActionResult> Ver(int id, bool descargar = false)
    {
        var a = await _svc.AbrirAsync(id);
        if (a is null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "private, no-store";
        return descargar ? File(a.Contenido, a.ContentType, a.NombreOriginal) : File(a.Contenido, a.ContentType);
    }
}
