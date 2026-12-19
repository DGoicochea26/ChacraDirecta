using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Web.Controllers;


[Authorize(Roles = Roles.Administrador + "," + Roles.Productor)]
public class PedidosController : AppController
{
    private readonly IPedidoService _svc;
    private readonly IProductorService _productores;

    public PedidosController(IPedidoService svc, IProductorService productores)
    {
        _svc = svc;
        _productores = productores;
    }

    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> Combos() =>
        Json(new { productores = User.IsInRole(Roles.Administrador) ? await _productores.ComboAsync() : Array.Empty<ComboItem>() });

    [HttpGet] public async Task<IActionResult> Listar([FromQuery] PedidoFiltro f) => Json(await _svc.ListarAsync(f));

    [HttpGet] public async Task<IActionResult> Resumen(DateTime? desde, DateTime? hasta) => Json(await _svc.ResumenAsync(desde, hasta));

    [HttpGet]
    public async Task<IActionResult> Detalle(int id)
    {
        var d = await _svc.DetalleAsync(id);
        return d is null ? NotFoundJson() : Json(d);
    }

    [Authorize(Roles = Roles.Productor)]
    [HttpPost]
    public async Task<IActionResult> CambiarEstado([FromBody] CambiarEstadoPedidoRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.CambiarEstadoAsync(r)) : Invalid();
}
