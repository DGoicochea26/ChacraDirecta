using ChacraDirecta.Web.Data;
using ChacraDirecta.Web.Models;

namespace ChacraDirecta.Web.Repositories;

public interface IPedidoRepository
{
    Task<PagedResult<PedidoItem>> ListarAsync(PedidoFiltro f);
    Task<PedidoResumen> ResumenAsync(int? productorId, DateTime? desde, DateTime? hasta);
    Task<PedidoDetalleModel?> DetalleAsync(int pedidoId, int? productorScope);
    Task CambiarEstadoAsync(CambiarEstadoPedidoRequest r, int usuarioId, int productorId);
}

public class PedidoRepository : RepositoryBase, IPedidoRepository
{
    public PedidoRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<PagedResult<PedidoItem>> ListarAsync(PedidoFiltro f) =>
        PagedAsync<PedidoItem>("dbo.usp_Pedido_Listar", new
        {
            Buscar = f.Q, f.Estado, Desde = f.Desde?.Date, Hasta = f.Hasta?.Date, f.ProductorId,
            Pagina = f.Page, TamPagina = f.PageSize
        }, f.Page, f.PageSize);

    public async Task<PedidoResumen> ResumenAsync(int? productorId, DateTime? desde, DateTime? hasta) =>
        await FirstAsync<PedidoResumen>("dbo.usp_Pedido_Resumen",
            new { ProductorId = productorId, Desde = desde?.Date, Hasta = hasta?.Date }) ?? new PedidoResumen();

    public Task<PedidoDetalleModel?> DetalleAsync(int pedidoId, int? productorScope) =>
        MultiAsync<PedidoDetalleModel?>("dbo.usp_Pedido_Detalle", new { PedidoId = pedidoId, ProductorIdScope = productorScope },
            async grid =>
            {
                var cab = await grid.ReadFirstOrDefaultAsync<PedidoCabecera>();
                if (cab is null) return null;
                return new PedidoDetalleModel
                {
                    Cabecera = cab,
                    Lineas = (await grid.ReadAsync<PedidoLinea>()).ToList(),
                    Historial = (await grid.ReadAsync<PedidoHistorialItem>()).ToList()
                };
            });

    public Task CambiarEstadoAsync(CambiarEstadoPedidoRequest r, int usuarioId, int productorId) =>
        ExecAsync("dbo.usp_Pedido_CambiarEstado", new
        {
            r.PedidoId, r.NuevoEstado, r.Motivo, UsuarioId = usuarioId, ProductorId = productorId
        });
}
