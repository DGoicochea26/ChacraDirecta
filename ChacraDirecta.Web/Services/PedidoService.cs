using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;

namespace ChacraDirecta.Web.Services;

public interface IPedidoService
{
    Task<PagedResult<PedidoItem>> ListarAsync(PedidoFiltro f);
    Task<PedidoResumen> ResumenAsync(DateTime? desde, DateTime? hasta);
    Task<PedidoDetalleModel?> DetalleAsync(int pedidoId);
    Task<ServiceResult> CambiarEstadoAsync(CambiarEstadoPedidoRequest r);
}

public class PedidoService : IPedidoService
{
    private readonly IPedidoRepository _repo;
    private readonly ICurrentUser _user;

    public PedidoService(IPedidoRepository repo, ICurrentUser user)
    {
        _repo = repo;
        _user = user;
    }

    public Task<PagedResult<PedidoItem>> ListarAsync(PedidoFiltro f)
    {
        f.Normalize();
        if (!string.IsNullOrEmpty(f.Estado) && !PedidoEstados.Todos.Contains(f.Estado)) f.Estado = null;
        
        if (_user.ProductorScope is int scope) f.ProductorId = scope;
        return _repo.ListarAsync(f);
    }

    public Task<PedidoResumen> ResumenAsync(DateTime? desde, DateTime? hasta) =>
        _repo.ResumenAsync(_user.ProductorScope, desde, hasta);

    public async Task<PedidoDetalleModel?> DetalleAsync(int pedidoId)
    {
        var d = await _repo.DetalleAsync(pedidoId, _user.ProductorScope);
        if (d is null) return null;
        
        if (_user.IsAdmin) return d;

        
        var c = d.Cabecera;
        d.Acciones = PedidoEstados.Siguientes(c.Estado)
            .Where(s => PedidoReglas.BloqueoPorPago(s, c.ModalidadPago, c.EstadoPago) is null)
            .ToList();
        d.AvisoPago = PedidoReglas.BloqueoDeAvance(c.Estado, c.ModalidadPago, c.EstadoPago);
        return d;
    }

    public Task<ServiceResult> CambiarEstadoAsync(CambiarEstadoPedidoRequest r) => SqlGuard.RunAsync(async () =>
    {
        if (_user.IsAdmin)
            return ServiceResult.Fail("El administrador solo supervisa los pedidos; los cambios de estado los realiza el productor.");
        var productorId = _user.ProductorId ?? throw new UnauthorizedAccessException("Tu cuenta no tiene un perfil de productor.");

        if (!PedidoEstados.Todos.Contains(r.NuevoEstado))
            return ServiceResult.Fail("El estado solicitado no es válido.");
        r.Motivo = string.IsNullOrWhiteSpace(r.Motivo) ? null : r.Motivo.Trim();
        if (PedidoEstados.RequiereMotivo(r.NuevoEstado) && r.Motivo is null)
            return ServiceResult.Fail("Indica el motivo del rechazo o cancelación.");

        var actual = await _repo.DetalleAsync(r.PedidoId, productorId);
        if (actual is null) return ServiceResult.Fail("El pedido no existe o no te pertenece.");
        if (!PedidoEstados.PuedeTransicionar(actual.Cabecera.Estado, r.NuevoEstado))
            return ServiceResult.Fail(PedidoReglas.TransicionInvalida(actual.Cabecera.Estado, r.NuevoEstado));

        
        
        if (PedidoReglas.BloqueoPorPago(r.NuevoEstado, actual.Cabecera.ModalidadPago, actual.Cabecera.EstadoPago) is { } bloqueo)
            return ServiceResult.Fail(bloqueo);

        await _repo.CambiarEstadoAsync(r, _user.UsuarioId, productorId);
        return ServiceResult.Success($"Pedido marcado como {r.NuevoEstado.ToLowerInvariant()}.");
    });
}
