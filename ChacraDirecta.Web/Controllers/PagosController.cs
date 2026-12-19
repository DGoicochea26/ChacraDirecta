using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Web.Controllers;


[Authorize(Roles = Roles.Cliente)]
public class PagosController : AppController
{
    private readonly IPagoService _svc;
    public PagosController(IPagoService svc) => _svc = svc;

    public IActionResult Index() => View();

    [HttpGet] public async Task<IActionResult> Listar([FromQuery] PagoClienteFiltro f) => Json(await _svc.ListarAsync(f));

    public async Task<IActionResult> Compra(int id)
    {
        var m = await _svc.DetalleCompraAsync(id);
        if (m is null)
        {
            TempData["Error"] = "No se encontró el pedido solicitado.";
            return RedirectToAction(nameof(Index));
        }
        return View(m);
    }

    [HttpPost]
    [RequestSizeLimit(ComprobanteValidator.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Registrar([FromForm] RegistrarPagoRequest r, IFormFile? comprobante)
    {
        if (!ModelState.IsValid) return Invalid();
        var archivo = await ArchivoSubido.DesdeAsync(comprobante, ComprobanteValidator.MaxBytes);
        var res = await _svc.RegistrarAsync(r, archivo);
        return res.Ok ? JsonOk(res.Message, res.Data?.PagoId) : JsonFail(res.Message, StatusCodes.Status409Conflict);
    }
}
