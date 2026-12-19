using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Web.Controllers;

[Authorize(Roles = Roles.Administrador)]
public class ProductoresController : AppController
{
    private readonly IProductorService _svc;
    private readonly IZonaService _zonas;

    public ProductoresController(IProductorService svc, IZonaService zonas)
    {
        _svc = svc;
        _zonas = zonas;
    }

    public IActionResult Index() => View();

    [HttpGet] public async Task<IActionResult> Combos() => Json(new { zonas = await _zonas.ComboAsync() });

    [HttpGet] public async Task<IActionResult> Listar([FromQuery] ProductorFiltro f) => Json(await _svc.ListarAsync(f));

    [HttpGet]
    public async Task<IActionResult> Obtener(int id)
    {
        var item = await _svc.ObtenerAsync(id);
        return item is null ? NotFoundJson() : Json(item);
    }

    [HttpPost]
    public async Task<IActionResult> Guardar([FromBody] ProductorRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.ActualizarAsync(r)) : Invalid();

    [HttpPost]
    public async Task<IActionResult> CambiarEstado([FromBody] EstadoRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.CambiarEstadoAsync(r.Id, r.Activo)) : Invalid();
}
