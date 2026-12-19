using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;

namespace ChacraDirecta.Web.Services;

public record ComprobanteArchivo(Stream Contenido, string ContentType, string NombreOriginal);

public interface IRevisionPagoService
{
    Task<PagedResult<PagoRevisionItem>> ListarAsync(PagoRevisionFiltro f);
    Task<PagoResumen> ResumenAsync();
    Task<PagoDetalleModel?> DetalleAsync(int pagoId);
    Task<ServiceResult> CambiarEstadoAsync(CambiarEstadoPagoRequest r);
}

public class RevisionPagoService : IRevisionPagoService
{
    private readonly IRevisionPagoRepository _repo;
    private readonly ICurrentUser _user;

    public RevisionPagoService(IRevisionPagoRepository repo, ICurrentUser user)
    {
        _repo = repo;
        _user = user;
    }

    private void ExigirAdmin()
    {
        if (!_user.IsAdmin) throw new UnauthorizedAccessException("Solo el administrador revisa pagos.");
    }

    public Task<PagedResult<PagoRevisionItem>> ListarAsync(PagoRevisionFiltro f)
    {
        ExigirAdmin();
        f.Normalize();
        if (!string.IsNullOrEmpty(f.Estado) && !PagoEstados.Todos.Contains(f.Estado)) f.Estado = null;
        return _repo.ListarAsync(f);
    }

    public Task<PagoResumen> ResumenAsync() { ExigirAdmin(); return _repo.ResumenAsync(); }

    public async Task<PagoDetalleModel?> DetalleAsync(int pagoId)
    {
        ExigirAdmin();
        var d = await _repo.DetalleAsync(pagoId);
        if (d is not null) d.Acciones = PagoEstados.Siguientes(d.Cabecera.Estado).ToList();
        return d;
    }

    public Task<ServiceResult> CambiarEstadoAsync(CambiarEstadoPagoRequest r) => SqlGuard.RunAsync(async () =>
    {
        ExigirAdmin();
        if (!PagoEstados.Todos.Contains(r.NuevoEstado) || r.NuevoEstado is PagoEstados.Pendiente or PagoEstados.Enviado)
            return ServiceResult.Fail("El estado solicitado no es válido.");
        r.Motivo = string.IsNullOrWhiteSpace(r.Motivo) ? null : r.Motivo.Trim();
        if (PagoEstados.RequiereMotivo(r.NuevoEstado) && r.Motivo is null)
            return ServiceResult.Fail("Indica el motivo del rechazo.");

        var actual = await _repo.DetalleAsync(r.PagoId);
        if (actual is null) return ServiceResult.Fail("El pago no existe.");
        if (!PagoEstados.PuedeTransicionar(actual.Cabecera.Estado, r.NuevoEstado))
            return ServiceResult.Fail($"No se puede cambiar un pago de \"{PagoEstados.Etiqueta(actual.Cabecera.Estado)}\" a \"{PagoEstados.Etiqueta(r.NuevoEstado)}\".");

        await _repo.CambiarEstadoAsync(r, _user.UsuarioId);
        return ServiceResult.Success(r.NuevoEstado == PagoEstados.Aprobado ? "Pago aprobado." :
                                     r.NuevoEstado == PagoEstados.Rechazado ? "Pago rechazado." : "Pago en revisión.");
    });
}
