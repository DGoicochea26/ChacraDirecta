using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Web.Controllers;

[Authorize(Roles = Roles.Cliente + "," + Roles.Administrador)]
public class CatalogoController : AppController
{
    private readonly ICatalogoService _svc;
    private readonly ICategoriaService _categorias;
    private readonly IZonaService _zonas;

    public CatalogoController(ICatalogoService svc, ICategoriaService categorias, IZonaService zonas)
    {
        _svc = svc;
        _categorias = categorias;
        _zonas = zonas;
    }

    public IActionResult Index() => View();

    
    public async Task<IActionResult> Producto(int id)
    {
        var d = await _svc.DetalleAsync(id);
        if (d is null)
        {
            TempData["Error"] = "El producto ya no está disponible.";
            return RedirectToAction(nameof(Index));
        }
        return View(d);
    }

    [HttpGet]
    public async Task<IActionResult> Filtros() =>
        Json(new { categorias = await _categorias.ComboAsync(), zonas = await _zonas.ComboAsync() });

    [HttpGet] public async Task<IActionResult> Listar([FromQuery] CatalogoFiltro f) => Json(await _svc.ListarAsync(f));

    [HttpGet]
    public async Task<IActionResult> Detalle(int id)
    {
        var d = await _svc.DetalleAsync(id);
        return d is null ? NotFoundJson() : Json(d);
    }
}
