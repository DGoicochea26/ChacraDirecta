using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Web.Controllers;

[Authorize(Roles = Roles.Administrador + "," + Roles.Productor)]
public class LotesController : AppController
{
    private readonly ILoteService _svc;
    private readonly IProductoService _productos;
    private readonly IProductorService _productores;

    public LotesController(ILoteService svc, IProductoService productos, IProductorService productores)
    {
        _svc = svc;
        _productos = productos;
        _productores = productores;
    }

    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> Combos()
    {
        var productos = await _productos.ComboAsync();
        IReadOnlyList<ComboItem> productores = User.IsInRole(Roles.Administrador)
            ? await _productores.ComboAsync()
            : Array.Empty<ComboItem>();
        return Json(new { productos, productores });
    }

    [HttpGet] public async Task<IActionResult> Listar([FromQuery] LoteFiltro f) => Json(await _svc.ListarAsync(f));

    [HttpGet]
    public async Task<IActionResult> Obtener(int id)
    {
        var item = await _svc.ObtenerAsync(id);
        return item is null ? NotFoundJson() : Json(item);
    }

    [HttpGet]
    public async Task<IActionResult> Historial(int id)
    {
        if (await _svc.ObtenerAsync(id) is null) return NotFoundJson();
        return Json(await _svc.HistorialAsync(id));
    }

    [HttpPost]
    public async Task<IActionResult> Guardar([FromBody] LoteRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.GuardarAsync(r)) : Invalid();

    [HttpPost]
    public async Task<IActionResult> AjustarStock([FromBody] StockRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.AjustarStockAsync(r)) : Invalid();

    [HttpPost]
    public async Task<IActionResult> CambiarEstado([FromBody] EstadoRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.CambiarEstadoAsync(r.Id, r.Activo)) : Invalid();

    [HttpPost]
    public async Task<IActionResult> Eliminar([FromBody] IdRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.EliminarAsync(r.Id)) : Invalid();
}
