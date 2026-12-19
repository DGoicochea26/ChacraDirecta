using ChacraDirecta.Web.Data;
using ChacraDirecta.Web.Models;

namespace ChacraDirecta.Web.Repositories;

public interface IMisPedidosRepository
{
    Task<PagedResult<CompraItem>> ListarAsync(int clienteId, CompraFiltro f);
    Task<CompraDetalleModel?> DetalleAsync(int compraId, int clienteId);
}

public class MisPedidosRepository : RepositoryBase, IMisPedidosRepository
{
    public MisPedidosRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<PagedResult<CompraItem>> ListarAsync(int clienteId, CompraFiltro f) =>
        PagedAsync<CompraItem>("dbo.usp_Compra_ListarCliente",
            new { ClienteId = clienteId, Buscar = f.Q, f.Estado, Pagina = f.Page, TamPagina = f.PageSize }, f.Page, f.PageSize);

    public Task<CompraDetalleModel?> DetalleAsync(int compraId, int clienteId) =>
        MultiAsync<CompraDetalleModel?>("dbo.usp_Compra_DetalleCliente", new { CompraId = compraId, ClienteId = clienteId },
            async grid =>
            {
                var cab = await grid.ReadFirstOrDefaultAsync<CompraCabecera>();
                if (cab is null) return null;
                return new CompraDetalleModel
                {
                    Cabecera = cab,
                    Pedidos = (await grid.ReadAsync<CompraPedidoItem>()).ToList(),
                    Lineas = (await grid.ReadAsync<CompraLinea>()).ToList()
                };
            });
}
