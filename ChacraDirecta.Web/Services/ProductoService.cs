using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;

namespace ChacraDirecta.Web.Services;

public interface IProductoService
{
    Task<PagedResult<ProductoItem>> ListarAsync(ProductoFiltro f);
    Task<ProductoItem?> ObtenerAsync(int id);
    Task<ServiceResult> GuardarAsync(ProductoRequest r);
    Task<ServiceResult> CambiarEstadoAsync(int id, bool activo);
    Task<ServiceResult> EliminarAsync(int id);
    Task<IReadOnlyList<ComboItem>> ComboAsync();
}

public class ProductoService : IProductoService
{
    private readonly IProductoRepository _repo;
    private readonly ICurrentUser _user;

    public ProductoService(IProductoRepository repo, ICurrentUser user)
    {
        _repo = repo;
        _user = user;
    }

    public Task<PagedResult<ProductoItem>> ListarAsync(ProductoFiltro f)
    {
        f.Normalize();
        
        if (_user.ProductorScope is int scope) f.ProductorId = scope;
        return _repo.ListarAsync(f);
    }

    public Task<ProductoItem?> ObtenerAsync(int id) => _repo.ObtenerAsync(id, _user.ProductorScope);

    public Task<IReadOnlyList<ComboItem>> ComboAsync() => _repo.ComboAsync(_user.ProductorScope);

    public Task<ServiceResult> GuardarAsync(ProductoRequest r) => SqlGuard.RunAsync(async () =>
    {
        var scope = _user.ProductorScope;
        var productorId = scope ?? r.ProductorId ?? 0;
        if (r.ProductoId is null && productorId <= 0)
            return ServiceResult.Fail("Selecciona el productor del producto.");

        r.Nombre = r.Nombre.Trim();
        var id = await _repo.GuardarAsync(r, productorId, scope);
        return ServiceResult.Success(r.ProductoId is null ? "Producto registrado correctamente." : "Producto actualizado correctamente.", id);
    });

    public Task<ServiceResult> CambiarEstadoAsync(int id, bool activo) => SqlGuard.RunAsync(async () =>
    {
        await _repo.CambiarEstadoAsync(id, activo, _user.ProductorScope);
        return ServiceResult.Success(activo ? "Producto activado." : "Producto desactivado.");
    });

    public Task<ServiceResult> EliminarAsync(int id) => SqlGuard.RunAsync(async () =>
    {
        await _repo.EliminarAsync(id, _user.ProductorScope);
        return ServiceResult.Success("Producto eliminado.");
    });
}
