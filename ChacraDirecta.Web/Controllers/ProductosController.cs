using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Web.Controllers;

[Authorize(Roles = Roles.Administrador + "," + Roles.Productor)]
public class ProductosController : AppController
{
    private readonly IProductoService _svc;
    private readonly ICategoriaService _categorias;
    private readonly IProductorService _productores;

    public ProductosController(IProductoService svc, ICategoriaService categorias, IProductorService productores)
    {
        _svc = svc;
        _categorias = categorias;
        _productores = productores;
    }

    public IActionResult Index() => View();

    
    [HttpGet]
    public async Task<IActionResult> Combos()
    {
        var categorias = await _categorias.ComboAsync();
        IReadOnlyList<ComboItem> productores = User.IsInRole(Roles.Administrador)
            ? await _productores.ComboAsync()
            : Array.Empty<ComboItem>();
        return Json(new { categorias, productores });
    }

    [HttpGet] public async Task<IActionResult> Listar([FromQuery] ProductoFiltro f) => Json(await _svc.ListarAsync(f));

    [HttpGet]
    public async Task<IActionResult> Obtener(int id)
    {
        var item = await _svc.ObtenerAsync(id);
        return item is null ? NotFoundJson() : Json(item);
    }

    [HttpPost]
    public async Task<IActionResult> Guardar([FromBody] ProductoRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.GuardarAsync(r)) : Invalid();

    [HttpPost]
    public async Task<IActionResult> CambiarEstado([FromBody] EstadoRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.CambiarEstadoAsync(r.Id, r.Activo)) : Invalid();

    [HttpPost]
    public async Task<IActionResult> Eliminar([FromBody] IdRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.EliminarAsync(r.Id)) : Invalid();
}
