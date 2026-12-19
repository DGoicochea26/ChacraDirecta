using System.ComponentModel.DataAnnotations;

namespace ChacraDirecta.Web.Models;

public class ProductorItem : IPagedRow
{
    public int ProductorId { get; set; }
    public int UsuarioId { get; set; }
    public string NombreChacra { get; set; } = "";
    public string Ubicacion { get; set; } = "";
    public string? Descripcion { get; set; }
    public bool Activo { get; set; }
    public string Responsable { get; set; } = "";
    public string Email { get; set; } = "";
    public int TotalProductos { get; set; }
    public string Zonas { get; set; } = "";
    public string ZonasIds { get; set; } = "";
    public int TotalRows { get; set; }
}

public class ProductorFiltro : PagedFilter
{
    public int? ZonaId { get; set; }
    public bool? Activo { get; set; }
}

public class ProductorRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Productor no válido.")]
    public int ProductorId { get; set; }

    [Required(ErrorMessage = "El nombre de la chacra es obligatorio.")]
    [StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
    public string NombreChacra { get; set; } = "";

    [Required(ErrorMessage = "La ubicación es obligatoria.")]
    [StringLength(120, ErrorMessage = "Máximo 120 caracteres.")]
    public string Ubicacion { get; set; } = "";

    [StringLength(300, ErrorMessage = "Máximo 300 caracteres.")]
    public string? Descripcion { get; set; }

    public bool Activo { get; set; } = true;
    public List<int> ZonasIds { get; set; } = new();
}
