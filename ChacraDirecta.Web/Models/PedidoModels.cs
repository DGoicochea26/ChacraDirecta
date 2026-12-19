using System.ComponentModel.DataAnnotations;

namespace ChacraDirecta.Web.Models;

public static class PedidoEstados
{
    public const string Pendiente = "Pendiente";
    public const string Aceptado = "Aceptado";
    public const string Preparado = "Preparado";
    public const string Entregado = "Entregado";
    public const string Rechazado = "Rechazado";
    public const string Cancelado = "Cancelado";

    public static readonly string[] Todos = { Pendiente, Aceptado, Preparado, Entregado, Rechazado, Cancelado };

    private static readonly Dictionary<string, string[]> Transiciones = new()
    {
        [Pendiente] = new[] { Aceptado, Rechazado },
        [Aceptado] = new[] { Preparado, Cancelado },
        [Preparado] = new[] { Entregado, Cancelado },
        [Entregado] = Array.Empty<string>(),
        [Rechazado] = Array.Empty<string>(),
        [Cancelado] = Array.Empty<string>()
    };

    public static IReadOnlyList<string> Siguientes(string actual) =>
        Transiciones.TryGetValue(actual, out var s) ? s : Array.Empty<string>();

    public static bool PuedeTransicionar(string actual, string nuevo) => Siguientes(actual).Contains(nuevo);

    public static bool RequiereMotivo(string nuevo) => nuevo == Rechazado || nuevo == Cancelado;
}








public static class PedidoReglas
{
    
    public static bool EsDespacho(string estado) => estado is PedidoEstados.Preparado or PedidoEstados.Entregado;

    public static bool ExigePagoAprobado(string? modalidad) => modalidad != ModalidadesPago.ContraEntrega;

    
    public static string? BloqueoPorPago(string nuevoEstado, string? modalidad, string? estadoPago)
    {
        if (!EsDespacho(nuevoEstado) || !ExigePagoAprobado(modalidad)) return null;
        if (estadoPago == PagoEstados.Aprobado) return null;
        var actual = PagoEstados.Etiqueta(estadoPago ?? PagoEstados.Pendiente).ToLowerInvariant();
        return nuevoEstado == PedidoEstados.Entregado
            ? $"No se puede marcar como entregado: el pago aún no está aprobado por el administrador (estado del pago: {actual})."
            : $"No se puede enviar el pedido: el administrador todavía no ha aprobado el pago (estado del pago: {actual}).";
    }

    
    public static string TransicionInvalida(string actual, string nuevo) =>
        nuevo == PedidoEstados.Entregado
            ? $"No se puede marcar como entregado un pedido que no ha sido enviado (estado actual: \"{actual}\")."
            : $"No se puede cambiar un pedido de \"{actual}\" a \"{nuevo}\".";

    
    public static string? BloqueoDeAvance(string estadoActual, string? modalidad, string? estadoPago)
    {
        foreach (var s in PedidoEstados.Siguientes(estadoActual))
            if (EsDespacho(s) && BloqueoPorPago(s, modalidad, estadoPago) is { } m) return m;
        return null;
    }
}


public class PedidoItem : IPagedRow
{
    public int PedidoId { get; set; }
    public string Codigo { get; set; } = "";
    public string CompraCodigo { get; set; } = "";
    public DateTime FechaCompra { get; set; }
    public DateTime FechaEntrega { get; set; }
    public string Zona { get; set; } = "";
    public string Cliente { get; set; } = "";
    public string Productor { get; set; } = "";
    public decimal Subtotal { get; set; }
    public string Estado { get; set; } = "";
    public string? Motivo { get; set; }
    public string Productos { get; set; } = "";
    
    public string EstadoPago { get; set; } = PagoEstados.Pendiente;
    public string ModalidadPago { get; set; } = ModalidadesPago.Anticipado;
    
    public string? BloqueoPago => PedidoReglas.BloqueoDeAvance(Estado, ModalidadPago, EstadoPago);
    public int TotalRows { get; set; }
}

public class PedidoFiltro : PagedFilter
{
    public string? Estado { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public int? ProductorId { get; set; }
}

public class PedidoResumen
{
    public int Pendientes { get; set; }
    public int EnProceso { get; set; }
    public int Entregados { get; set; }
    public int Cerrados { get; set; }
    public decimal ImporteVendido { get; set; }
}

public class PedidoCabecera
{
    public int PedidoId { get; set; }
    public string Codigo { get; set; } = "";
    public string CompraCodigo { get; set; } = "";
    public DateTime FechaCompra { get; set; }
    public DateTime FechaEntrega { get; set; }
    public string DireccionEntrega { get; set; } = "";
    public string Zona { get; set; } = "";
    public string Cliente { get; set; } = "";
    public string ClienteEmail { get; set; } = "";
    public string? ClienteTelefono { get; set; }
    public string Productor { get; set; } = "";
    public decimal Subtotal { get; set; }
    public string Estado { get; set; } = "";
    public string? Motivo { get; set; }
    public DateTime FechaActualizacion { get; set; }
    
    public string EstadoPago { get; set; } = PagoEstados.Pendiente;
    public string ModalidadPago { get; set; } = ModalidadesPago.Anticipado;
}

public class PedidoLinea
{
    public int DetalleId { get; set; }
    public string Producto { get; set; } = "";
    public string UnidadMedida { get; set; } = "";
    public DateTime FechaCosecha { get; set; }
    public decimal Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Importe { get; set; }
}

public class PedidoHistorialItem
{
    public DateTime Fecha { get; set; }
    public string? EstadoAnterior { get; set; }
    public string EstadoNuevo { get; set; } = "";
    public string? Motivo { get; set; }
    public string Usuario { get; set; } = "";
}

public class PedidoDetalleModel
{
    public PedidoCabecera Cabecera { get; set; } = new();
    public List<PedidoLinea> Lineas { get; set; } = new();
    public List<PedidoHistorialItem> Historial { get; set; } = new();
    
    public List<string> Acciones { get; set; } = new();
    
    public string? AvisoPago { get; set; }
}

public class CambiarEstadoPedidoRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Pedido no válido.")]
    public int PedidoId { get; set; }

    [Required(ErrorMessage = "Selecciona el nuevo estado.")]
    public string NuevoEstado { get; set; } = "";

    [StringLength(200, ErrorMessage = "Máximo 200 caracteres.")]
    public string? Motivo { get; set; }
}


public class CompraItem : IPagedRow
{
    public int CompraId { get; set; }
    public string Codigo { get; set; } = "";
    public DateTime FechaCompra { get; set; }
    public DateTime FechaEntrega { get; set; }
    public string Zona { get; set; } = "";
    public decimal Total { get; set; }
    public decimal TotalVigente { get; set; }
    public string Estado { get; set; } = "";
    public int PedidosTotal { get; set; }
    public int PedidosEntregados { get; set; }
    public int TotalRows { get; set; }
}

public class CompraFiltro : PagedFilter
{
    public string? Estado { get; set; }
}

public class CompraCabecera
{
    public int CompraId { get; set; }
    public string Codigo { get; set; } = "";
    public DateTime FechaCompra { get; set; }
    public DateTime FechaEntrega { get; set; }
    public string DireccionEntrega { get; set; } = "";
    public string Zona { get; set; } = "";
    public decimal Subtotal { get; set; }
    public decimal CostoEnvio { get; set; }
    public decimal Total { get; set; }
    public decimal TotalVigente { get; set; }
    public string Estado { get; set; } = "";
}

public class CompraPedidoItem
{
    public int PedidoId { get; set; }
    public string Codigo { get; set; } = "";
    public string Productor { get; set; } = "";
    public string Ubicacion { get; set; } = "";
    public decimal Subtotal { get; set; }
    public string Estado { get; set; } = "";
    public string? Motivo { get; set; }
    public DateTime FechaActualizacion { get; set; }
}

public class CompraLinea
{
    public int PedidoId { get; set; }
    public string Producto { get; set; } = "";
    public string UnidadMedida { get; set; } = "";
    public string? ImagenUrl { get; set; }
    public decimal Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Importe { get; set; }
}

public class CompraDetalleModel
{
    public CompraCabecera Cabecera { get; set; } = new();
    public List<CompraPedidoItem> Pedidos { get; set; } = new();
    public List<CompraLinea> Lineas { get; set; } = new();
}
