using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Web.Controllers;

[Authorize(Roles = Roles.Cliente)]
public class MisPedidosController : AppController
{
    private readonly IMisPedidosService _svc;
    public MisPedidosController(IMisPedidosService svc) => _svc = svc;

    public IActionResult Index() => View();

    [HttpGet] public async Task<IActionResult> Listar([FromQuery] CompraFiltro f) => Json(await _svc.ListarAsync(f));

    public async Task<IActionResult> Detalle(int id)
    {
        var d = await _svc.DetalleAsync(id);
        if (d is null)
        {
            TempData["Error"] = "No se encontró el pedido solicitado.";
            return RedirectToAction(nameof(Index));
        }
        return View(d);
    }
}
