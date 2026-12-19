using ChacraDirecta.Web.Data;
using ChacraDirecta.Web.Models;

namespace ChacraDirecta.Web.Repositories;

public interface IPagoRepository
{
    Task<PagedResult<PagoClienteItem>> ListarAsync(int clienteId, PagoClienteFiltro f);
    Task<PagoCompraModel?> DetalleCompraAsync(int compraId, int clienteId);
    Task<PagoRegistrado?> RegistrarAsync(int clienteId, RegistrarPagoRequest r, ArchivoGuardado a);
    Task<ComprobanteInfo?> ComprobanteAsync(int pagoId, int? clienteScope);
}

public class PagoRepository : RepositoryBase, IPagoRepository
{
    public PagoRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<PagedResult<PagoClienteItem>> ListarAsync(int clienteId, PagoClienteFiltro f) =>
        PagedAsync<PagoClienteItem>("dbo.usp_Pago_ListarCliente",
            new { ClienteId = clienteId, Buscar = f.Q, f.EstadoPago, Pagina = f.Page, TamPagina = f.PageSize }, f.Page, f.PageSize);

    public Task<PagoCompraModel?> DetalleCompraAsync(int compraId, int clienteId) =>
        MultiAsync<PagoCompraModel?>("dbo.usp_Pago_DetalleCompra", new { CompraId = compraId, ClienteId = clienteId }, async grid =>
        {
            var compra = await grid.ReadFirstOrDefaultAsync<PagoCompraInfo>();
            if (compra is null) return null;
            return new PagoCompraModel { Compra = compra, Pagos = (await grid.ReadAsync<PagoRegistroItem>()).ToList() };
        });

    public Task<PagoRegistrado?> RegistrarAsync(int clienteId, RegistrarPagoRequest r, ArchivoGuardado a) =>
        FirstAsync<PagoRegistrado>("dbo.usp_Pago_Registrar", new
        {
            ClienteId = clienteId, r.CompraId, r.MetodoPago, r.NumeroOperacion, FechaPago = r.FechaPago!.Value.Date,
            a.NombreOriginal, a.NombreArchivo, a.ContentType, a.Extension, TamanoBytes = a.Tamano, Hash = a.Hash
        });

    public Task<ComprobanteInfo?> ComprobanteAsync(int pagoId, int? clienteScope) =>
        FirstAsync<ComprobanteInfo>("dbo.usp_Pago_Comprobante", new { PagoId = pagoId, ClienteIdScope = clienteScope });
}
