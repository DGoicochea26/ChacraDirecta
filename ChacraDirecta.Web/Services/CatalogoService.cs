using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;

namespace ChacraDirecta.Web.Services;

public interface ICatalogoService
{
    Task<PagedResult<CatalogoItem>> ListarAsync(CatalogoFiltro f);
    Task<CatalogoDetalle?> DetalleAsync(int productoId);
}

public class CatalogoService : ICatalogoService
{
    private readonly ICatalogoRepository _repo;
    public CatalogoService(ICatalogoRepository repo) => _repo = repo;

    public Task<PagedResult<CatalogoItem>> ListarAsync(CatalogoFiltro f)
    {
        if (f.PageSize == 10) f.PageSize = 12;
        f.Normalize(12, 60);
        return _repo.ListarAsync(f);
    }

    public Task<CatalogoDetalle?> DetalleAsync(int productoId) => _repo.DetalleAsync(productoId);
}
