using System.ComponentModel.DataAnnotations;

namespace ChacraDirecta.Web.Models;

public class ProductoItem : IPagedRow
{
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = "";
    public string UnidadMedida { get; set; } = "";
    public string? Descripcion { get; set; }
    public string? ImagenUrl { get; set; }
    public int CategoriaId { get; set; }
    public string Categoria { get; set; } = "";
    public int ProductorId { get; set; }
    public string Productor { get; set; } = "";
    public bool Activo { get; set; }
    public decimal? PrecioDesde { get; set; }
    public decimal StockDisponible { get; set; }
    public int TotalRows { get; set; }
}

public class ProductoFiltro : PagedFilter
{
    public int? CategoriaId { get; set; }
    public int? ProductorId { get; set; }
    public bool? Activo { get; set; }
}

public class ProductoRequest
{
    public int? ProductoId { get; set; }

    
    public int? ProductorId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona una categoría.")]
    public int CategoriaId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
    public string Nombre { get; set; } = "";

    [Required(ErrorMessage = "Selecciona la unidad de medida.")]
    [StringLength(15, ErrorMessage = "Máximo 15 caracteres.")]
    public string UnidadMedida { get; set; } = "";

    [StringLength(300, ErrorMessage = "Máximo 300 caracteres.")]
    public string? Descripcion { get; set; }

    [Url(ErrorMessage = "Ingresa una URL válida (https://…).")]
    [StringLength(300, ErrorMessage = "Máximo 300 caracteres.")]
    public string? ImagenUrl { get; set; }

    public bool Activo { get; set; } = true;
}
