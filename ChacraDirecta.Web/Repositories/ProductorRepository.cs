using ChacraDirecta.Web.Data;
using ChacraDirecta.Web.Models;

namespace ChacraDirecta.Web.Repositories;

public interface IProductorRepository
{
    Task<PagedResult<ProductorItem>> ListarAsync(ProductorFiltro f);
    Task<ProductorItem?> ObtenerAsync(int id);
    Task ActualizarAsync(ProductorRequest r);
    Task CambiarEstadoAsync(int id, bool activo);
    Task<IReadOnlyList<ComboItem>> ComboAsync();
}

public class ProductorRepository : RepositoryBase, IProductorRepository
{
    public ProductorRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<PagedResult<ProductorItem>> ListarAsync(ProductorFiltro f) =>
        PagedAsync<ProductorItem>("dbo.usp_Productor_Listar",
            new { Buscar = f.Q, f.ZonaId, f.Activo, Pagina = f.Page, TamPagina = f.PageSize }, f.Page, f.PageSize);

    public Task<ProductorItem?> ObtenerAsync(int id) =>
        FirstAsync<ProductorItem>("dbo.usp_Productor_Obtener", new { ProductorId = id });

    public Task ActualizarAsync(ProductorRequest r) =>
        ScalarIdAsync("dbo.usp_Productor_Actualizar", new
        {
            r.ProductorId, r.NombreChacra, r.Ubicacion, r.Descripcion, r.Activo,
            ZonasIds = string.Join(",", r.ZonasIds.Distinct())
        });

    public Task CambiarEstadoAsync(int id, bool activo) =>
        ExecAsync("dbo.usp_Productor_CambiarEstado", new { ProductorId = id, Activo = activo });

    public Task<IReadOnlyList<ComboItem>> ComboAsync() =>
        ListAsync<ComboItem>("dbo.usp_Productor_ListarCombo");
}
