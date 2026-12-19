using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Web.Controllers;

[Authorize(Roles = Roles.Administrador)]
public class CategoriasController : AppController
{
    private readonly ICategoriaService _svc;
    public CategoriasController(ICategoriaService svc) => _svc = svc;

    public IActionResult Index() => View();

    [HttpGet] public async Task<IActionResult> Listar([FromQuery] CategoriaFiltro f) => Json(await _svc.ListarAsync(f));

    [HttpGet]
    public async Task<IActionResult> Obtener(int id)
    {
        var item = await _svc.ObtenerAsync(id);
        return item is null ? NotFoundJson() : Json(item);
    }

    [HttpPost]
    public async Task<IActionResult> Guardar([FromBody] CategoriaRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.GuardarAsync(r)) : Invalid();

    [HttpPost]
    public async Task<IActionResult> CambiarEstado([FromBody] EstadoRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.CambiarEstadoAsync(r.Id, r.Activo)) : Invalid();

    [HttpPost]
    public async Task<IActionResult> Eliminar([FromBody] IdRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.EliminarAsync(r.Id)) : Invalid();
}
