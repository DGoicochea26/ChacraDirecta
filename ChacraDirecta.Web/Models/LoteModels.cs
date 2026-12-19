using System.ComponentModel.DataAnnotations;

namespace ChacraDirecta.Web.Models;

public class LoteItem : IPagedRow
{
    public int LoteId { get; set; }
    public int ProductoId { get; set; }
    public string Producto { get; set; } = "";
    public string UnidadMedida { get; set; } = "";
    public int ProductorId { get; set; }
    public string Productor { get; set; } = "";
    public DateTime FechaCosecha { get; set; }
    public DateTime FechaVencimiento { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal StockInicial { get; set; }
    public decimal StockActual { get; set; }
    public bool Activo { get; set; }
    public string Estado { get; set; } = "";
    public int TotalRows { get; set; }
}

public class LoteFiltro : PagedFilter
{
    public int? ProductoId { get; set; }
    public int? ProductorId { get; set; }
    public string? Estado { get; set; }
}

public class LoteRequest
{
    public int? LoteId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona el producto.")]
    public int ProductoId { get; set; }

    [Required(ErrorMessage = "Indica la fecha de cosecha.")]
    public DateTime? FechaCosecha { get; set; }

    [Required(ErrorMessage = "Indica la fecha de vencimiento.")]
    public DateTime? FechaVencimiento { get; set; }

    [Range(0.01, 99999.99, ErrorMessage = "El precio debe ser mayor que cero.")]
    public decimal PrecioUnitario { get; set; }

    
    [Range(0, 999999.99, ErrorMessage = "Cantidad no válida.")]
    public decimal? Stock { get; set; }

    public bool Activo { get; set; } = true;
}

public class StockRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Lote no válido.")]
    public int LoteId { get; set; }

    [Required(ErrorMessage = "Selecciona el tipo de movimiento.")]
    [RegularExpression("^(Ingreso|Merma|Ajuste)$", ErrorMessage = "Tipo de movimiento no válido.")]
    public string Tipo { get; set; } = "";

    [Range(0, 999999.99, ErrorMessage = "Cantidad no válida.")]
    public decimal Cantidad { get; set; }

    [StringLength(200, ErrorMessage = "Máximo 200 caracteres.")]
    public string? Motivo { get; set; }
}

public class LoteMovimientoItem
{
    public int MovimientoId { get; set; }
    public DateTime Fecha { get; set; }
    public string Tipo { get; set; } = "";
    public decimal Cantidad { get; set; }
    public decimal StockResultante { get; set; }
    public string? Motivo { get; set; }
    public string Usuario { get; set; } = "";
}
