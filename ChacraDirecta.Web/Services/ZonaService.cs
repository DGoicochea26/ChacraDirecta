using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;

namespace ChacraDirecta.Web.Services;

public interface IZonaService
{
    Task<PagedResult<ZonaItem>> ListarAsync(ZonaFiltro f);
    Task<ZonaItem?> ObtenerAsync(int id);
    Task<ServiceResult> GuardarAsync(ZonaRequest r);
    Task<ServiceResult> CambiarEstadoAsync(int id, bool activo);
    Task<ServiceResult> EliminarAsync(int id);
    Task<IReadOnlyList<ComboItem>> ComboAsync();
}

public class ZonaService : IZonaService
{
    private readonly IZonaRepository _repo;
    public ZonaService(IZonaRepository repo) => _repo = repo;

    public Task<PagedResult<ZonaItem>> ListarAsync(ZonaFiltro f) { f.Normalize(); return _repo.ListarAsync(f); }
    public Task<ZonaItem?> ObtenerAsync(int id) => _repo.ObtenerAsync(id);
    public Task<IReadOnlyList<ComboItem>> ComboAsync() => _repo.ComboAsync();

    public Task<ServiceResult> GuardarAsync(ZonaRequest r) => SqlGuard.RunAsync(async () =>
    {
        r.Nombre = r.Nombre.Trim();
        r.CostoEnvio = Math.Round(r.CostoEnvio, 2);
        var id = await _repo.GuardarAsync(r);
        return ServiceResult.Success(r.ZonaId is null ? "Zona registrada correctamente." : "Zona actualizada correctamente.", id);
    });

    public Task<ServiceResult> CambiarEstadoAsync(int id, bool activo) => SqlGuard.RunAsync(async () =>
    {
        await _repo.CambiarEstadoAsync(id, activo);
        return ServiceResult.Success(activo ? "Zona activada." : "Zona desactivada.");
    });

    public Task<ServiceResult> EliminarAsync(int id) => SqlGuard.RunAsync(async () =>
    {
        await _repo.EliminarAsync(id);
        return ServiceResult.Success("Zona eliminada.");
    });
}
