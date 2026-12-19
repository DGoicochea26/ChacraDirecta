using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Web.Controllers;

[Authorize(Roles = Roles.Administrador)]
public class UsuariosController : AppController
{
    private readonly IUsuarioAdminService _svc;
    private readonly IZonaService _zonas;

    public UsuariosController(IUsuarioAdminService svc, IZonaService zonas)
    {
        _svc = svc;
        _zonas = zonas;
    }

    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> Combos() =>
        Json(new { roles = await _svc.RolesAsync(), zonas = await _zonas.ComboAsync() });

    [HttpGet] public async Task<IActionResult> Listar([FromQuery] UsuarioAdminFiltro f) => Json(await _svc.ListarAsync(f));

    [HttpGet]
    public async Task<IActionResult> Obtener(int id)
    {
        var item = await _svc.ObtenerAsync(id);
        return item is null ? NotFoundJson() : Json(item);
    }

    [HttpPost]
    public async Task<IActionResult> Guardar([FromBody] UsuarioAdminRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.GuardarAsync(r)) : Invalid();

    [HttpPost]
    public async Task<IActionResult> CambiarEstado([FromBody] EstadoRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.CambiarEstadoAsync(r.Id, r.Activo)) : Invalid();

    [HttpPost]
    public async Task<IActionResult> Eliminar([FromBody] IdRequest r) =>
        ModelState.IsValid ? FromResult(await _svc.EliminarAsync(r.Id)) : Invalid();
}
