using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;
using ChacraDirecta.Web.Services;

namespace ChacraDirecta.Tests;

public class FakeUser : ICurrentUser
{
    public int UsuarioId { get; set; } = 7;
    public string Rol { get; set; } = Roles.Cliente;
    public int? ProductorId { get; set; }
    public bool IsAdmin => Rol == Roles.Administrador;
    public int? ProductorScope => IsAdmin ? null : ProductorId ?? throw new UnauthorizedAccessException("Sin perfil de productor.");

    public static FakeUser Cliente(int id = 7) => new() { UsuarioId = id, Rol = Roles.Cliente };
    public static FakeUser Productor(int id = 20, int productorId = 5) => new() { UsuarioId = id, Rol = Roles.Productor, ProductorId = productorId };
    public static FakeUser Admin() => new() { UsuarioId = 1, Rol = Roles.Administrador };
}

public class FakeCarritoRepo : ICarritoRepository
{
    public List<CarritoLinea> Lineas { get; set; } = new();
    public CompraConfirmada? Respuesta { get; set; } = new() { CompraId = 1, Codigo = "CD-TEST-000001" };
    public int? UltimoClienteLeido, UltimoClienteConfirmado, UltimoClienteAgregado, UltimoClienteQuitado, UltimoClienteActualizado;
    public int Agregados, Confirmaciones;

    public Task<IReadOnlyList<CarritoLinea>> ObtenerAsync(int clienteId) { UltimoClienteLeido = clienteId; return Task.FromResult<IReadOnlyList<CarritoLinea>>(Lineas); }
    public Task<int> AgregarAsync(int clienteId, int loteId, decimal cantidad) { Agregados++; UltimoClienteAgregado = clienteId; return Task.FromResult(1); }
    public Task<int> ActualizarCantidadAsync(int clienteId, int loteId, decimal cantidad) { UltimoClienteActualizado = clienteId; return Task.FromResult(1); }
    public Task<int> QuitarAsync(int clienteId, int loteId) { UltimoClienteQuitado = clienteId; return Task.FromResult(0); }
    public Task VaciarAsync(int clienteId) => Task.CompletedTask;
    public Task<int> ContarAsync(int clienteId) => Task.FromResult(Lineas.Count);
    public Task<IReadOnlyList<ZonaCarrito>> ZonasDisponiblesAsync(int clienteId) => Task.FromResult<IReadOnlyList<ZonaCarrito>>(new List<ZonaCarrito>());
    public Task<CompraConfirmada?> ConfirmarAsync(int clienteId, ConfirmarCompraRequest r) { Confirmaciones++; UltimoClienteConfirmado = clienteId; return Task.FromResult(Respuesta); }
}

public class FakePedidoRepo : IPedidoRepository
{
    public PedidoDetalleModel? Detalle { get; set; }
    public PedidoFiltro? UltimoFiltro { get; set; }
    public int? ScopeDetalle, ProductorCambio, UsuarioCambio;
    public int Cambios;
    public CambiarEstadoPedidoRequest? UltimoCambio;

    public Task<PagedResult<PedidoItem>> ListarAsync(PedidoFiltro f) { UltimoFiltro = f; return Task.FromResult(new PagedResult<PedidoItem>(new List<PedidoItem>(), 0, f.Page, f.PageSize)); }
    public Task<PedidoResumen> ResumenAsync(int? productorId, DateTime? desde, DateTime? hasta) => Task.FromResult(new PedidoResumen());
    public Task<PedidoDetalleModel?> DetalleAsync(int pedidoId, int? productorScope) { ScopeDetalle = productorScope; return Task.FromResult(Detalle); }
    public Task CambiarEstadoAsync(CambiarEstadoPedidoRequest r, int usuarioId, int productorId) { Cambios++; UltimoCambio = r; ProductorCambio = productorId; UsuarioCambio = usuarioId; return Task.CompletedTask; }

    public static PedidoDetalleModel ConEstado(string estado, string estadoPago = PagoEstados.Pendiente, string modalidad = ModalidadesPago.Anticipado) =>
        new() { Cabecera = new PedidoCabecera { PedidoId = 10, Codigo = "CD-TEST-000001-P1", Estado = estado, EstadoPago = estadoPago, ModalidadPago = modalidad } };
}

public class FakeMisPedidosRepo : IMisPedidosRepository
{
    public int? ClienteListado, ClienteDetalle;
    public Task<PagedResult<CompraItem>> ListarAsync(int clienteId, CompraFiltro f) { ClienteListado = clienteId; return Task.FromResult(new PagedResult<CompraItem>(new List<CompraItem>(), 0, f.Page, f.PageSize)); }
    public Task<CompraDetalleModel?> DetalleAsync(int compraId, int clienteId) { ClienteDetalle = clienteId; return Task.FromResult<CompraDetalleModel?>(null); }
}

public class FakeStorage : IComprobanteStorage
{
    public List<string> Guardados { get; } = new();
    public List<string> Eliminados { get; } = new();
    public Stream? Contenido { get; set; }

    public Task<string> GuardarAsync(byte[] contenido, string extension)
    {
        var n = Guid.NewGuid().ToString("N") + extension;
        Guardados.Add(n);
        return Task.FromResult(n);
    }
    public Stream? Abrir(string nombreArchivo) => Contenido;
    public void Eliminar(string nombreArchivo) => Eliminados.Add(nombreArchivo);
}

public class FakePagoRepo : IPagoRepository
{
    public PagoCompraModel? Compra { get; set; }
    public Exception? ErrorAlRegistrar { get; set; }
    public ComprobanteInfo? Comprobante { get; set; }
    public int Registros;
    public int? UltimoCliente, ScopeComprobante;
    public ArchivoGuardado? UltimoArchivo;

    public Task<PagedResult<PagoClienteItem>> ListarAsync(int clienteId, PagoClienteFiltro f) { UltimoCliente = clienteId; return Task.FromResult(new PagedResult<PagoClienteItem>(new List<PagoClienteItem>(), 0, f.Page, f.PageSize)); }
    public Task<PagoCompraModel?> DetalleCompraAsync(int compraId, int clienteId) { UltimoCliente = clienteId; return Task.FromResult(Compra); }
    public Task<PagoRegistrado?> RegistrarAsync(int clienteId, RegistrarPagoRequest r, ArchivoGuardado a)
    {
        if (ErrorAlRegistrar is not null) throw ErrorAlRegistrar;
        Registros++; UltimoCliente = clienteId; UltimoArchivo = a;
        return Task.FromResult<PagoRegistrado?>(new PagoRegistrado { PagoId = 99, Importe = Compra?.Compra.Importe ?? 0 });
    }
    public Task<ComprobanteInfo?> ComprobanteAsync(int pagoId, int? clienteScope) { ScopeComprobante = clienteScope; return Task.FromResult(Comprobante); }

    public static PagoCompraModel ConEstado(string estadoPago, string estadoCompra = "Confirmada", decimal importe = 50m) =>
        new() { Compra = new PagoCompraInfo { CompraId = 1, Codigo = "CD-TEST-000001", EstadoPago = estadoPago, EstadoCompra = estadoCompra, Importe = importe } };
}

public class FakeRevisionRepo : IRevisionPagoRepository
{
    public PagoDetalleModel? Detalle { get; set; }
    public int Cambios;
    public int? UltimoAdmin;
    public CambiarEstadoPagoRequest? UltimoCambio;

    public Task<PagedResult<PagoRevisionItem>> ListarAsync(PagoRevisionFiltro f) => Task.FromResult(new PagedResult<PagoRevisionItem>(new List<PagoRevisionItem>(), 0, f.Page, f.PageSize));
    public Task<PagoResumen> ResumenAsync() => Task.FromResult(new PagoResumen());
    public Task<PagoDetalleModel?> DetalleAsync(int pagoId) => Task.FromResult(Detalle);
    public Task CambiarEstadoAsync(CambiarEstadoPagoRequest r, int adminId) { Cambios++; UltimoCambio = r; UltimoAdmin = adminId; return Task.CompletedTask; }

    public static PagoDetalleModel ConEstado(string estado) => new() { Cabecera = new PagoCabecera { PagoId = 5, Estado = estado } };
}
