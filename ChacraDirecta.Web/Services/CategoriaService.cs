using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;

namespace ChacraDirecta.Web.Services;

public interface ICategoriaService
{
    Task<PagedResult<CategoriaItem>> ListarAsync(CategoriaFiltro f);
    Task<CategoriaItem?> ObtenerAsync(int id);
    Task<ServiceResult> GuardarAsync(CategoriaRequest r);
    Task<ServiceResult> CambiarEstadoAsync(int id, bool activo);
    Task<ServiceResult> EliminarAsync(int id);
    Task<IReadOnlyList<ComboItem>> ComboAsync();
}

public class CategoriaService : ICategoriaService
{
    private readonly ICategoriaRepository _repo;
    public CategoriaService(ICategoriaRepository repo) => _repo = repo;

    public Task<PagedResult<CategoriaItem>> ListarAsync(CategoriaFiltro f) { f.Normalize(); return _repo.ListarAsync(f); }
    public Task<CategoriaItem?> ObtenerAsync(int id) => _repo.ObtenerAsync(id);
    public Task<IReadOnlyList<ComboItem>> ComboAsync() => _repo.ComboAsync();

    public Task<ServiceResult> GuardarAsync(CategoriaRequest r) => SqlGuard.RunAsync(async () =>
    {
        r.Nombre = r.Nombre.Trim();
        var id = await _repo.GuardarAsync(r);
        return ServiceResult.Success(r.CategoriaId is null ? "Categoría registrada correctamente." : "Categoría actualizada correctamente.", id);
    });

    public Task<ServiceResult> CambiarEstadoAsync(int id, bool activo) => SqlGuard.RunAsync(async () =>
    {
        await _repo.CambiarEstadoAsync(id, activo);
        return ServiceResult.Success(activo ? "Categoría activada." : "Categoría desactivada.");
    });

    public Task<ServiceResult> EliminarAsync(int id) => SqlGuard.RunAsync(async () =>
    {
        await _repo.EliminarAsync(id);
        return ServiceResult.Success("Categoría eliminada.");
    });
}
