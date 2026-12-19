using ChacraDirecta.Web.Data;
using ChacraDirecta.Web.Models;

namespace ChacraDirecta.Web.Repositories;

public interface ICarritoRepository
{
    Task<IReadOnlyList<CarritoLinea>> ObtenerAsync(int clienteId);
    Task<int> AgregarAsync(int clienteId, int loteId, decimal cantidad);
    Task<int> ActualizarCantidadAsync(int clienteId, int loteId, decimal cantidad);
    Task<int> QuitarAsync(int clienteId, int loteId);
    Task VaciarAsync(int clienteId);
    Task<int> ContarAsync(int clienteId);
    Task<IReadOnlyList<ZonaCarrito>> ZonasDisponiblesAsync(int clienteId);
    Task<CompraConfirmada?> ConfirmarAsync(int clienteId, ConfirmarCompraRequest r);
}

public class CarritoRepository : RepositoryBase, ICarritoRepository
{
    public CarritoRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<IReadOnlyList<CarritoLinea>> ObtenerAsync(int clienteId) =>
        ListAsync<CarritoLinea>("dbo.usp_Carrito_Obtener", new { ClienteId = clienteId });

    public Task<int> AgregarAsync(int clienteId, int loteId, decimal cantidad) =>
        ScalarIdAsync("dbo.usp_Carrito_Agregar", new { ClienteId = clienteId, LoteId = loteId, Cantidad = cantidad });

    public Task<int> ActualizarCantidadAsync(int clienteId, int loteId, decimal cantidad) =>
        ScalarIdAsync("dbo.usp_Carrito_ActualizarCantidad", new { ClienteId = clienteId, LoteId = loteId, Cantidad = cantidad });

    public Task<int> QuitarAsync(int clienteId, int loteId) =>
        ScalarIdAsync("dbo.usp_Carrito_Quitar", new { ClienteId = clienteId, LoteId = loteId });

    public Task VaciarAsync(int clienteId) => ExecAsync("dbo.usp_Carrito_Vaciar", new { ClienteId = clienteId });

    public Task<int> ContarAsync(int clienteId) => ScalarIdAsync("dbo.usp_Carrito_Contar", new { ClienteId = clienteId });

    public Task<IReadOnlyList<ZonaCarrito>> ZonasDisponiblesAsync(int clienteId) =>
        ListAsync<ZonaCarrito>("dbo.usp_Carrito_ZonasDisponibles", new { ClienteId = clienteId });

    public Task<CompraConfirmada?> ConfirmarAsync(int clienteId, ConfirmarCompraRequest r) =>
        FirstAsync<CompraConfirmada>("dbo.usp_Compra_Confirmar", new
        {
            ClienteId = clienteId, r.ZonaId, DireccionEntrega = r.DireccionEntrega,
            FechaEntrega = r.FechaEntrega!.Value.Date, ClaveIdempotencia = r.ClaveIdempotencia!.Value
        });
}
