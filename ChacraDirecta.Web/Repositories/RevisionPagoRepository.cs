using ChacraDirecta.Web.Data;
using ChacraDirecta.Web.Models;

namespace ChacraDirecta.Web.Repositories;

public interface IRevisionPagoRepository
{
    Task<PagedResult<PagoRevisionItem>> ListarAsync(PagoRevisionFiltro f);
    Task<PagoResumen> ResumenAsync();
    Task<PagoDetalleModel?> DetalleAsync(int pagoId);
    Task CambiarEstadoAsync(CambiarEstadoPagoRequest r, int adminId);
}

public class RevisionPagoRepository : RepositoryBase, IRevisionPagoRepository
{
    public RevisionPagoRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<PagedResult<PagoRevisionItem>> ListarAsync(PagoRevisionFiltro f) =>
        PagedAsync<PagoRevisionItem>("dbo.usp_Pago_Revision_Listar",
            new { Buscar = f.Q, f.Estado, Desde = f.Desde?.Date, Hasta = f.Hasta?.Date, Pagina = f.Page, TamPagina = f.PageSize },
            f.Page, f.PageSize);

    public async Task<PagoResumen> ResumenAsync() =>
        await FirstAsync<PagoResumen>("dbo.usp_Pago_Resumen") ?? new PagoResumen();

    public Task<PagoDetalleModel?> DetalleAsync(int pagoId) =>
        MultiAsync<PagoDetalleModel?>("dbo.usp_Pago_Detalle", new { PagoId = pagoId }, async grid =>
        {
            var cab = await grid.ReadFirstOrDefaultAsync<PagoCabecera>();
            if (cab is null) return null;
            return new PagoDetalleModel { Cabecera = cab, Historial = (await grid.ReadAsync<PagoHistorialItem>()).ToList() };
        });

    public Task CambiarEstadoAsync(CambiarEstadoPagoRequest r, int adminId) =>
        ExecAsync("dbo.usp_Pago_CambiarEstado", new { r.PagoId, r.NuevoEstado, r.Motivo, AdminId = adminId });
}
