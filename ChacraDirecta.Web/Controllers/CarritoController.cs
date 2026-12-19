using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Web.Controllers;

[Authorize(Roles = Roles.Cliente)]
public class CarritoController : AppController
{
    private readonly ICarritoService _svc;
    public CarritoController(ICarritoService svc) => _svc = svc;

    public IActionResult Index() => View();

    [HttpGet] public async Task<IActionResult> Obtener() => Json(await _svc.ObtenerAsync());
    [HttpGet] public async Task<IActionResult> Contar() => Json(new { items = await _svc.ContarAsync() });

    [HttpPost]
    public async Task<IActionResult> Agregar([FromBody] CarritoCantidadRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.AgregarAsync(r)) : Invalid();

    [HttpPost]
    public async Task<IActionResult> ActualizarCantidad([FromBody] CarritoCantidadRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.ActualizarCantidadAsync(r)) : Invalid();

    [HttpPost]
    public async Task<IActionResult> Quitar([FromBody] IdRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.QuitarAsync(r.Id)) : Invalid();

    [HttpPost]
    public async Task<IActionResult> Vaciar() => FromResult(await _svc.VaciarAsync());

    public async Task<IActionResult> Checkout()
    {
        var carrito = await _svc.ObtenerAsync();
        if (carrito.Lineas.Count == 0)
        {
            TempData["Error"] = "Tu carrito está vacío.";
            return RedirectToAction(nameof(Index));
        }
        if (carrito.TieneProblemas)
        {
            TempData["Error"] = "Hay productos no disponibles en tu carrito. Revísalos antes de continuar.";
            return RedirectToAction(nameof(Index));
        }
        ViewBag.Zonas = await _svc.ZonasDisponiblesAsync();
        return View(carrito);
    }

    [HttpPost]
    public async Task<IActionResult> Confirmar([FromBody] ConfirmarCompraRequest r)
    {
        if (!ModelState.IsValid) return Invalid();
        var res = await _svc.ConfirmarAsync(r);
        if (!res.Ok || res.Data is null) return JsonFail(res.Message, StatusCodes.Status409Conflict);
        return new JsonResult(new
        {
            ok = true, message = res.Message, id = res.Data.CompraId, codigo = res.Data.Codigo,
            url = Url.Action("Detalle", "MisPedidos", new { id = res.Data.CompraId })
        });
    }
}
