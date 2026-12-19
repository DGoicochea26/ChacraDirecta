using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;

namespace ChacraDirecta.Web.Services;

public interface IMisPedidosService
{
    Task<PagedResult<CompraItem>> ListarAsync(CompraFiltro f);
    Task<CompraDetalleModel?> DetalleAsync(int compraId);
}

public class MisPedidosService : IMisPedidosService
{
    private readonly IMisPedidosRepository _repo;
    private readonly ICurrentUser _user;

    public MisPedidosService(IMisPedidosRepository repo, ICurrentUser user)
    {
        _repo = repo;
        _user = user;
    }

    private int ClienteId => _user.UsuarioId > 0 ? _user.UsuarioId : throw new UnauthorizedAccessException("Debes iniciar sesión.");

    public Task<PagedResult<CompraItem>> ListarAsync(CompraFiltro f)
    {
        f.Normalize();
        if (f.Estado is not (null or "Confirmada" or "Entregada" or "Cancelada")) f.Estado = null;
        return _repo.ListarAsync(ClienteId, f);
    }

    public Task<CompraDetalleModel?> DetalleAsync(int compraId) => _repo.DetalleAsync(compraId, ClienteId);
}
