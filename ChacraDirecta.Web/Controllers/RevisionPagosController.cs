using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Web.Controllers;


[Authorize(Roles = Roles.Administrador)]
public class RevisionPagosController : AppController
{
    private readonly IRevisionPagoService _svc;
    public RevisionPagosController(IRevisionPagoService svc) => _svc = svc;

    public IActionResult Index() => View();

    [HttpGet] public async Task<IActionResult> Listar([FromQuery] PagoRevisionFiltro f) => Json(await _svc.ListarAsync(f));
    [HttpGet] public async Task<IActionResult> Resumen() => Json(await _svc.ResumenAsync());

    [HttpGet]
    public async Task<IActionResult> Detalle(int id)
    {
        var d = await _svc.DetalleAsync(id);
        return d is null ? NotFoundJson() : Json(d);
    }

    [HttpPost]
    public async Task<IActionResult> CambiarEstado([FromBody] CambiarEstadoPagoRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.CambiarEstadoAsync(r)) : Invalid();
}
