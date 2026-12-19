using ChacraDirecta.Web.Data;
using ChacraDirecta.Web.Models;

namespace ChacraDirecta.Web.Repositories;

public interface ILoteRepository
{
    Task<PagedResult<LoteItem>> ListarAsync(LoteFiltro f);
    Task<LoteItem?> ObtenerAsync(int id, int? scope);
    Task<int> GuardarAsync(LoteRequest r, int usuarioId, int? scope);
    Task<decimal> AjustarStockAsync(StockRequest r, int usuarioId, int? scope);
    Task<IReadOnlyList<LoteMovimientoItem>> HistorialAsync(int id, int? scope);
    Task CambiarEstadoAsync(int id, bool activo, int? scope);
    Task EliminarAsync(int id, int? scope);
}

public class LoteRepository : RepositoryBase, ILoteRepository
{
    public LoteRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<PagedResult<LoteItem>> ListarAsync(LoteFiltro f) =>
        PagedAsync<LoteItem>("dbo.usp_Lote_Listar",
            new { Buscar = f.Q, f.ProductoId, f.ProductorId, f.Estado, Pagina = f.Page, TamPagina = f.PageSize },
            f.Page, f.PageSize);

    public Task<LoteItem?> ObtenerAsync(int id, int? scope) =>
        FirstAsync<LoteItem>("dbo.usp_Lote_Obtener", new { LoteId = id, ProductorIdScope = scope });

    public Task<int> GuardarAsync(LoteRequest r, int usuarioId, int? scope) =>
        ScalarIdAsync("dbo.usp_Lote_Guardar", new
        {
            r.LoteId, r.ProductoId, FechaCosecha = r.FechaCosecha!.Value.Date,
            FechaVencimiento = r.FechaVencimiento!.Value.Date, r.PrecioUnitario, r.Stock, r.Activo,
            UsuarioId = usuarioId, ProductorIdScope = scope
        });

    public async Task<decimal> AjustarStockAsync(StockRequest r, int usuarioId, int? scope)
    {
        return await MultiAsync("dbo.usp_Lote_AjustarStock",
            new { r.LoteId, r.Tipo, r.Cantidad, r.Motivo, UsuarioId = usuarioId, ProductorIdScope = scope },
            async grid => await grid.ReadFirstAsync<decimal>());
    }

    public Task<IReadOnlyList<LoteMovimientoItem>> HistorialAsync(int id, int? scope) =>
        ListAsync<LoteMovimientoItem>("dbo.usp_Lote_Historial", new { LoteId = id, ProductorIdScope = scope });

    public Task CambiarEstadoAsync(int id, bool activo, int? scope) =>
        ExecAsync("dbo.usp_Lote_CambiarEstado", new { LoteId = id, Activo = activo, ProductorIdScope = scope });

    public Task EliminarAsync(int id, int? scope) =>
        ExecAsync("dbo.usp_Lote_Eliminar", new { LoteId = id, ProductorIdScope = scope });
}
