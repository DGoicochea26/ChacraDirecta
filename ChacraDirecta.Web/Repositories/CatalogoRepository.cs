using ChacraDirecta.Web.Data;
using ChacraDirecta.Web.Models;

namespace ChacraDirecta.Web.Repositories;

public interface ICatalogoRepository
{
    Task<PagedResult<CatalogoItem>> ListarAsync(CatalogoFiltro f);
    Task<CatalogoDetalle?> DetalleAsync(int productoId);
}

public class CatalogoRepository : RepositoryBase, ICatalogoRepository
{
    public CatalogoRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<PagedResult<CatalogoItem>> ListarAsync(CatalogoFiltro f) =>
        PagedAsync<CatalogoItem>("dbo.usp_Catalogo_Listar",
            new { Buscar = f.Q, f.CategoriaId, f.ZonaId, f.Orden, Pagina = f.Page, TamPagina = f.PageSize }, f.Page, f.PageSize);

    public Task<CatalogoDetalle?> DetalleAsync(int productoId) =>
        MultiAsync<CatalogoDetalle?>("dbo.usp_Catalogo_Detalle", new { ProductoId = productoId }, async grid =>
        {
            var producto = await grid.ReadFirstOrDefaultAsync<CatalogoProducto>();
            if (producto is null) return null;
            var lotes = (await grid.ReadAsync<CatalogoLote>()).ToList();
            var zonas = (await grid.ReadAsync<ZonaInfo>()).ToList();
            return new CatalogoDetalle { Producto = producto, Lotes = lotes, Zonas = zonas };
        });
}
