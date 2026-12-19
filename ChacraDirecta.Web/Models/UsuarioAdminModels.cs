using System.ComponentModel.DataAnnotations;

namespace ChacraDirecta.Web.Models;

public class UsuarioAdminItem : IPagedRow
{
    public int UsuarioId { get; set; }
    public int RolId { get; set; }
    public string Rol { get; set; } = "";
    public string Nombres { get; set; } = "";
    public string Apellidos { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Telefono { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaRegistro { get; set; }
    public int? ProductorId { get; set; }
    public string? NombreChacra { get; set; }
    public string? Ubicacion { get; set; }
    public string? DescripcionChacra { get; set; }
    public string ZonasIds { get; set; } = "";
    public int TotalRows { get; set; }
}

public class UsuarioAdminFiltro : PagedFilter
{
    public int? RolId { get; set; }
    public bool? Activo { get; set; }
}

public class UsuarioAdminRequest
{
    public int? UsuarioId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un rol.")]
    public int RolId { get; set; }

    [Required(ErrorMessage = "Los nombres son obligatorios.")]
    [StringLength(80, ErrorMessage = "Máximo 80 caracteres.")]
    public string Nombres { get; set; } = "";

    [Required(ErrorMessage = "Los apellidos son obligatorios.")]
    [StringLength(80, ErrorMessage = "Máximo 80 caracteres.")]
    public string Apellidos { get; set; } = "";

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "Correo no válido.")]
    [StringLength(120, ErrorMessage = "Máximo 120 caracteres.")]
    public string Email { get; set; } = "";

    [RegularExpression(@"^\d{9}$", ErrorMessage = "El teléfono debe tener 9 dígitos.")]
    public string? Telefono { get; set; }

    
    [StringLength(60, ErrorMessage = "Máximo 60 caracteres.")]
    public string? Password { get; set; }

    public bool Activo { get; set; } = true;

    [StringLength(100, ErrorMessage = "Máximo 100 caracteres.")]
    public string? NombreChacra { get; set; }

    [StringLength(120, ErrorMessage = "Máximo 120 caracteres.")]
    public string? Ubicacion { get; set; }

    [StringLength(300, ErrorMessage = "Máximo 300 caracteres.")]
    public string? DescripcionChacra { get; set; }

    public List<int> ZonasIds { get; set; } = new();
}
