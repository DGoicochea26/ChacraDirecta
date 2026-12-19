using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;

namespace ChacraDirecta.Web.Services;

public interface IProductorService
{
    Task<PagedResult<ProductorItem>> ListarAsync(ProductorFiltro f);
    Task<ProductorItem?> ObtenerAsync(int id);
    Task<ServiceResult> ActualizarAsync(ProductorRequest r);
    Task<ServiceResult> CambiarEstadoAsync(int id, bool activo);
    Task<IReadOnlyList<ComboItem>> ComboAsync();
}

public class ProductorService : IProductorService
{
    private readonly IProductorRepository _repo;
    public ProductorService(IProductorRepository repo) => _repo = repo;

    public Task<PagedResult<ProductorItem>> ListarAsync(ProductorFiltro f) { f.Normalize(); return _repo.ListarAsync(f); }
    public Task<ProductorItem?> ObtenerAsync(int id) => _repo.ObtenerAsync(id);
    public Task<IReadOnlyList<ComboItem>> ComboAsync() => _repo.ComboAsync();

    public Task<ServiceResult> ActualizarAsync(ProductorRequest r) => SqlGuard.RunAsync(async () =>
    {
        r.NombreChacra = r.NombreChacra.Trim();
        r.Ubicacion = r.Ubicacion.Trim();
        await _repo.ActualizarAsync(r);
        return ServiceResult.Success("Productor actualizado correctamente.", r.ProductorId);
    });

    public Task<ServiceResult> CambiarEstadoAsync(int id, bool activo) => SqlGuard.RunAsync(async () =>
    {
        await _repo.CambiarEstadoAsync(id, activo);
        return ServiceResult.Success(activo ? "Productor activado." : "Productor desactivado.");
    });
}
