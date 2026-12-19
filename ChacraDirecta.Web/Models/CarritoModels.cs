using System.ComponentModel.DataAnnotations;

namespace ChacraDirecta.Web.Models;

public class CarritoLinea
{
    public int LoteId { get; set; }
    public int ProductoId { get; set; }
    public string Producto { get; set; } = "";
    public string UnidadMedida { get; set; } = "";
    public string? ImagenUrl { get; set; }
    public int ProductorId { get; set; }
    public string Productor { get; set; } = "";
    public decimal Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal StockActual { get; set; }
    public DateTime FechaVencimiento { get; set; }
    
    public string? Problema { get; set; }

    public decimal Importe => Math.Round(Cantidad * PrecioUnitario, 2);
    public bool VendeEnteros => Unidades.EsEntera(UnidadMedida);
}

public class CarritoModel
{
    public List<CarritoLinea> Lineas { get; set; } = new();
    public decimal Subtotal => Lineas.Sum(l => l.Importe);
    public int TotalItems => Lineas.Count;
    public bool TieneProblemas => Lineas.Any(l => l.Problema != null);
    public bool PuedeConfirmar => Lineas.Count > 0 && !TieneProblemas;
}

public class ZonaCarrito
{
    public int ZonaId { get; set; }
    public string Nombre { get; set; } = "";
    public decimal CostoEnvio { get; set; }
}


public class CarritoCantidadRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Lote no válido.")]
    public int LoteId { get; set; }

    [Range(0.01, 9999.99, ErrorMessage = "La cantidad debe estar entre 0.01 y 9999.99.")]
    public decimal Cantidad { get; set; }
}

public class ConfirmarCompraRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona la zona de entrega.")]
    public int ZonaId { get; set; }

    [Required(ErrorMessage = "Ingresa la dirección de entrega.")]
    [StringLength(200, MinimumLength = 5, ErrorMessage = "La dirección debe tener entre 5 y 200 caracteres.")]
    public string DireccionEntrega { get; set; } = "";

    [Required(ErrorMessage = "Selecciona la fecha de entrega.")]
    public DateTime? FechaEntrega { get; set; }

    
    [Required(ErrorMessage = "Solicitud no válida. Recarga la página.")]
    public Guid? ClaveIdempotencia { get; set; }
}

public class CompraConfirmada
{
    public int CompraId { get; set; }
    public string Codigo { get; set; } = "";
    public bool Repetida { get; set; }
}
