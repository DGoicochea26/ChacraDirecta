using System.ComponentModel.DataAnnotations;

namespace ChacraDirecta.Web.Models;

public class CategoriaItem : IPagedRow
{
    public int CategoriaId { get; set; }
    public string Nombre { get; set; } = "";
    public bool Activo { get; set; }
    public int TotalProductos { get; set; }
    public int TotalRows { get; set; }
}

public class CategoriaFiltro : PagedFilter
{
    public bool? Activo { get; set; }
}

public class CategoriaRequest
{
    public int? CategoriaId { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(60, ErrorMessage = "Máximo 60 caracteres.")]
    public string Nombre { get; set; } = "";

    public bool Activo { get; set; } = true;
}
