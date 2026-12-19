using System.ComponentModel.DataAnnotations;

namespace ChacraDirecta.Web.Models;

public static class PagoEstados
{
    public const string Pendiente = "Pendiente";
    public const string Enviado = "Enviado";
    public const string EnRevision = "EnRevision";
    public const string Aprobado = "Aprobado";
    public const string Rechazado = "Rechazado";

    public static readonly string[] Todos = { Pendiente, Enviado, EnRevision, Aprobado, Rechazado };

    public static string Etiqueta(string estado) => estado switch
    {
        Pendiente => "Pendiente de pago",
        Enviado => "Comprobante enviado",
        EnRevision => "En revisión",
        Aprobado => "Pago aprobado",
        Rechazado => "Pago rechazado",
        _ => estado
    };

    
    public static IReadOnlyList<string> Siguientes(string actual) => actual switch
    {
        Enviado => new[] { EnRevision },
        EnRevision => new[] { Aprobado, Rechazado },
        _ => Array.Empty<string>()
    };

    public static bool PuedeTransicionar(string actual, string nuevo) => Siguientes(actual).Contains(nuevo);
    public static bool RequiereMotivo(string nuevo) => nuevo == Rechazado;

    
    public static bool PuedeRegistrarPago(string estadoPago, string estadoCompra, decimal importe) =>
        importe > 0 && estadoCompra != "Cancelada" && (estadoPago == Pendiente || estadoPago == Rechazado);
}

public static class MetodosPago
{
    public static readonly string[] Todos = { "Transferencia", "Yape", "Plin", "Deposito" };
}






public static class ModalidadesPago
{
    public const string Anticipado = "Anticipado";
    public const string ContraEntrega = "ContraEntrega";

    public static readonly string[] Todas = { Anticipado, ContraEntrega };
}


public class ArchivoSubido
{
    public string NombreOriginal { get; set; } = "";
    public long Tamano { get; set; }
    public byte[] Contenido { get; set; } = Array.Empty<byte>();

    
    public static async Task<ArchivoSubido?> DesdeAsync(IFormFile? file, int maxBytes)
    {
        if (file is null) return null;
        var a = new ArchivoSubido { NombreOriginal = file.FileName ?? "", Tamano = file.Length };
        if (file.Length <= 0 || file.Length > maxBytes) return a;
        using var ms = new MemoryStream((int)file.Length);
        await file.CopyToAsync(ms);
        a.Contenido = ms.ToArray();
        return a;
    }
}

public record ArchivoGuardado(string NombreOriginal, string NombreArchivo, string ContentType, string Extension, int Tamano, string Hash);
public record ComprobanteInfo(string NombreArchivo, string NombreOriginal, string ContentType, string Extension);


public class PagoClienteItem : IPagedRow
{
    public int CompraId { get; set; }
    public string Codigo { get; set; } = "";
    public DateTime FechaCompra { get; set; }
    public string EstadoCompra { get; set; } = "";
    public decimal Importe { get; set; }
    public string EstadoPago { get; set; } = "";
    public string? MotivoRechazo { get; set; }
    public int TotalRows { get; set; }
}

public class PagoClienteFiltro : PagedFilter
{
    public string? EstadoPago { get; set; }
}

public class PagoCompraInfo
{
    public int CompraId { get; set; }
    public string Codigo { get; set; } = "";
    public DateTime FechaCompra { get; set; }
    public string EstadoCompra { get; set; } = "";
    public decimal Importe { get; set; }
    public string EstadoPago { get; set; } = "";
}

public class PagoRegistroItem
{
    public int PagoId { get; set; }
    public decimal Importe { get; set; }
    public string MetodoPago { get; set; } = "";
    public string NumeroOperacion { get; set; } = "";
    public DateTime FechaPago { get; set; }
    public string Estado { get; set; } = "";
    public string? MotivoRechazo { get; set; }
    public DateTime FechaRegistro { get; set; }
    public string NombreOriginal { get; set; } = "";
    public string ContentType { get; set; } = "";
}

public class PagoCompraModel
{
    public PagoCompraInfo Compra { get; set; } = new();
    public List<PagoRegistroItem> Pagos { get; set; } = new();
    public bool PuedePagar => PagoEstados.PuedeRegistrarPago(Compra.EstadoPago, Compra.EstadoCompra, Compra.Importe);
}


public class RegistrarPagoRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Pedido no válido.")]
    public int CompraId { get; set; }

    [Required(ErrorMessage = "Selecciona el método de pago.")]
    public string MetodoPago { get; set; } = "";

    [Required(ErrorMessage = "Ingresa el número de operación.")]
    [StringLength(40, MinimumLength = 4, ErrorMessage = "El número de operación debe tener entre 4 y 40 caracteres.")]
    public string NumeroOperacion { get; set; } = "";

    [Required(ErrorMessage = "Indica la fecha del pago.")]
    public DateTime? FechaPago { get; set; }
}

public class PagoRegistrado
{
    public int PagoId { get; set; }
    public decimal Importe { get; set; }
}


public class PagoRevisionItem : IPagedRow
{
    public int PagoId { get; set; }
    public string CompraCodigo { get; set; } = "";
    public string Cliente { get; set; } = "";
    public decimal Importe { get; set; }
    public string MetodoPago { get; set; } = "";
    public string NumeroOperacion { get; set; } = "";
    public DateTime FechaPago { get; set; }
    public DateTime FechaRegistro { get; set; }
    public string Estado { get; set; } = "";
    public int TotalRows { get; set; }
}

public class PagoRevisionFiltro : PagedFilter
{
    public string? Estado { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
}

public class PagoResumen
{
    public int Enviados { get; set; }
    public int EnRevision { get; set; }
    public int Aprobados { get; set; }
    public int Rechazados { get; set; }
    public decimal ImporteAprobado { get; set; }
}

public class PagoCabecera
{
    public int PagoId { get; set; }
    public int CompraId { get; set; }
    public string CompraCodigo { get; set; } = "";
    public string Cliente { get; set; } = "";
    public string ClienteEmail { get; set; } = "";
    public decimal Importe { get; set; }
    public string MetodoPago { get; set; } = "";
    public string NumeroOperacion { get; set; } = "";
    public DateTime FechaPago { get; set; }
    public string Estado { get; set; } = "";
    public string? MotivoRechazo { get; set; }
    public DateTime FechaRegistro { get; set; }
    public string? RevisadoPor { get; set; }
    public DateTime? FechaRevision { get; set; }
    public string NombreOriginal { get; set; } = "";
    public string ContentType { get; set; } = "";
    public string Extension { get; set; } = "";
    public int TamanoBytes { get; set; }
}

public class PagoHistorialItem
{
    public DateTime Fecha { get; set; }
    public string? EstadoAnterior { get; set; }
    public string EstadoNuevo { get; set; } = "";
    public string? Motivo { get; set; }
    public string Usuario { get; set; } = "";
}

public class PagoDetalleModel
{
    public PagoCabecera Cabecera { get; set; } = new();
    public List<PagoHistorialItem> Historial { get; set; } = new();
    public List<string> Acciones { get; set; } = new();
}

public class CambiarEstadoPagoRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Pago no válido.")]
    public int PagoId { get; set; }

    [Required(ErrorMessage = "Selecciona el nuevo estado.")]
    public string NuevoEstado { get; set; } = "";

    [StringLength(200, ErrorMessage = "Máximo 200 caracteres.")]
    public string? Motivo { get; set; }
}
