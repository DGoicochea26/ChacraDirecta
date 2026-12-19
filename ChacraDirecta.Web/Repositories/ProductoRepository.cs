using ChacraDirecta.Web.Data;
using ChacraDirecta.Web.Models;

namespace ChacraDirecta.Web.Repositories;

public interface IProductoRepository
{
    Task<PagedResult<ProductoItem>> ListarAsync(ProductoFiltro f);
    Task<ProductoItem?> ObtenerAsync(int id, int? scope);
    Task<int> GuardarAsync(ProductoRequest r, int productorId, int? scope);
    Task CambiarEstadoAsync(int id, bool activo, int? scope);
    Task EliminarAsync(int id, int? scope);
    Task<IReadOnlyList<ComboItem>> ComboAsync(int? scope);
}

public class ProductoRepository : RepositoryBase, IProductoRepository
{
    public ProductoRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<PagedResult<ProductoItem>> ListarAsync(ProductoFiltro f) =>
        PagedAsync<ProductoItem>("dbo.usp_Producto_Listar",
            new { Buscar = f.Q, f.CategoriaId, f.ProductorId, f.Activo, Pagina = f.Page, TamPagina = f.PageSize },
            f.Page, f.PageSize);

    public Task<ProductoItem?> ObtenerAsync(int id, int? scope) =>
        FirstAsync<ProductoItem>("dbo.usp_Producto_Obtener", new { ProductoId = id, ProductorIdScope = scope });

    public Task<int> GuardarAsync(ProductoRequest r, int productorId, int? scope) =>
        ScalarIdAsync("dbo.usp_Producto_Guardar", new
        {
            r.ProductoId, ProductorId = productorId, r.CategoriaId, r.Nombre, r.UnidadMedida,
            r.Descripcion, r.ImagenUrl, r.Activo, ProductorIdScope = scope
        });

    public Task CambiarEstadoAsync(int id, bool activo, int? scope) =>
        ExecAsync("dbo.usp_Producto_CambiarEstado", new { ProductoId = id, Activo = activo, ProductorIdScope = scope });

    public Task EliminarAsync(int id, int? scope) =>
        ExecAsync("dbo.usp_Producto_Eliminar", new { ProductoId = id, ProductorIdScope = scope });

    public Task<IReadOnlyList<ComboItem>> ComboAsync(int? scope) =>
        ListAsync<ComboItem>("dbo.usp_Producto_ListarCombo", new { ProductorIdScope = scope });
}
