using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;

namespace ChacraDirecta.Web.Services;

public interface IComprobanteService
{
    Task<ComprobanteArchivo?> AbrirAsync(int pagoId);
}

public class ComprobanteService : IComprobanteService
{
    private readonly IPagoRepository _repo;
    private readonly IComprobanteStorage _storage;
    private readonly ICurrentUser _user;

    public ComprobanteService(IPagoRepository repo, IComprobanteStorage storage, ICurrentUser user)
    {
        _repo = repo;
        _storage = storage;
        _user = user;
    }

    
    public async Task<ComprobanteArchivo?> AbrirAsync(int pagoId)
    {
        int? scope;
        if (_user.IsAdmin) scope = null;
        else if (_user.Rol == Roles.Cliente && _user.UsuarioId > 0) scope = _user.UsuarioId;
        else throw new UnauthorizedAccessException("No tienes permiso para ver comprobantes.");

        var info = await _repo.ComprobanteAsync(pagoId, scope);
        if (info is null) return null;
        var stream = _storage.Abrir(info.NombreArchivo);
        return stream is null ? null : new ComprobanteArchivo(stream, info.ContentType, info.NombreOriginal);
    }
}
