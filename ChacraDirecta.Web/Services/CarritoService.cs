using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;

namespace ChacraDirecta.Web.Services;

public interface ICarritoService
{
    Task<CarritoModel> ObtenerAsync();
    Task<int> ContarAsync();
    Task<IReadOnlyList<ZonaCarrito>> ZonasDisponiblesAsync();
    Task<ServiceResult> AgregarAsync(CarritoCantidadRequest r);
    Task<ServiceResult> ActualizarCantidadAsync(CarritoCantidadRequest r);
    Task<ServiceResult> QuitarAsync(int loteId);
    Task<ServiceResult> VaciarAsync();
    Task<ServiceResult<CompraConfirmada>> ConfirmarAsync(ConfirmarCompraRequest r);
}

public class CarritoService : ICarritoService
{
    private readonly ICarritoRepository _repo;
    private readonly ICurrentUser _user;

    public CarritoService(ICarritoRepository repo, ICurrentUser user)
    {
        _repo = repo;
        _user = user;
    }

    
    private int ClienteId => _user.UsuarioId > 0
        ? _user.UsuarioId
        : throw new UnauthorizedAccessException("Debes iniciar sesión.");

    public async Task<CarritoModel> ObtenerAsync() =>
        new CarritoModel { Lineas = (await _repo.ObtenerAsync(ClienteId)).ToList() };

    public Task<int> ContarAsync() => _repo.ContarAsync(ClienteId);
    public Task<IReadOnlyList<ZonaCarrito>> ZonasDisponiblesAsync() => _repo.ZonasDisponiblesAsync(ClienteId);

    public Task<ServiceResult> AgregarAsync(CarritoCantidadRequest r) => SqlGuard.RunAsync(async () =>
    {
        if (r.Cantidad <= 0) return ServiceResult.Fail("La cantidad debe ser mayor que cero.");
        var items = await _repo.AgregarAsync(ClienteId, r.LoteId, Math.Round(r.Cantidad, 2));
        return ServiceResult.Success("Producto agregado al carrito.", items);
    });

    public Task<ServiceResult> ActualizarCantidadAsync(CarritoCantidadRequest r) => SqlGuard.RunAsync(async () =>
    {
        if (r.Cantidad <= 0) return ServiceResult.Fail("La cantidad debe ser mayor que cero. Para quitar el producto usa Eliminar.");
        var items = await _repo.ActualizarCantidadAsync(ClienteId, r.LoteId, Math.Round(r.Cantidad, 2));
        return ServiceResult.Success("Cantidad actualizada.", items);
    });

    public Task<ServiceResult> QuitarAsync(int loteId) => SqlGuard.RunAsync(async () =>
    {
        var items = await _repo.QuitarAsync(ClienteId, loteId);
        return ServiceResult.Success("Producto eliminado del carrito.", items);
    });

    public Task<ServiceResult> VaciarAsync() => SqlGuard.RunAsync(async () =>
    {
        await _repo.VaciarAsync(ClienteId);
        return ServiceResult.Success("Carrito vaciado.", 0);
    });

    public async Task<ServiceResult<CompraConfirmada>> ConfirmarAsync(ConfirmarCompraRequest r)
    {
        var clienteId = ClienteId;
        var entrega = r.FechaEntrega?.Date;
        if (entrega is null || r.ClaveIdempotencia is null)
            return ServiceResult<CompraConfirmada>.Fail("Completa todos los datos de entrega.");

        var hoy = DateTime.Today;
        if (entrega < hoy.AddDays(1) || entrega > hoy.AddDays(14))
            return ServiceResult<CompraConfirmada>.Fail("La fecha de entrega debe estar entre mañana y los próximos 14 días.");

        r.DireccionEntrega = r.DireccionEntrega.Trim();
        if (r.DireccionEntrega.Length < 5)
            return ServiceResult<CompraConfirmada>.Fail("Ingresa una dirección de entrega válida.");

        
        var carrito = await ObtenerAsync();
        if (carrito.Lineas.Count == 0)
            return ServiceResult<CompraConfirmada>.Fail("Tu carrito está vacío.");
        if (carrito.TieneProblemas)
            return ServiceResult<CompraConfirmada>.Fail("Hay productos no disponibles en tu carrito. Revísalos antes de confirmar.");

        try
        {
            var res = await _repo.ConfirmarAsync(clienteId, r);
            return res is null
                ? ServiceResult<CompraConfirmada>.Fail("No se pudo registrar el pedido.")
                : ServiceResult<CompraConfirmada>.Success(
                    res.Repetida ? "Este pedido ya estaba registrado." : "Pedido registrado correctamente.", res);
        }
        catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number >= 50000 && ex.Number < 60000)
        {
            return ServiceResult<CompraConfirmada>.Fail(ex.Message);
        }
    }
}
