using System.ComponentModel.DataAnnotations;

namespace ChacraDirecta.Web.Models;

public class ZonaItem : IPagedRow
{
    public int ZonaId { get; set; }
    public string Nombre { get; set; } = "";
    public decimal CostoEnvio { get; set; }
    public bool Activo { get; set; }
    public int TotalProductores { get; set; }
    public int TotalRows { get; set; }
}

public class ZonaFiltro : PagedFilter
{
    public bool? Activo { get; set; }
}

public class ZonaRequest
{
    public int? ZonaId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(60, ErrorMessage = "Máximo 60 caracteres.")]
    public string Nombre { get; set; } = "";

    [Range(0, 999.99, ErrorMessage = "El costo debe estar entre 0 y 999.99.")]
    public decimal CostoEnvio { get; set; }

    public bool Activo { get; set; } = true;
}
