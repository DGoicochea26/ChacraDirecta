namespace ChacraDirecta.Web.Models;

public static class Roles
{
    public const string Administrador = "Administrador";
    public const string Productor = "Productor";
    public const string Cliente = "Cliente";
}

public class Usuario
{
    public int UsuarioId { get; set; }
    public int RolId { get; set; }
    public string Rol { get; set; } = "";
    public string Nombres { get; set; } = "";
    public string Apellidos { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public bool Activo { get; set; }
    public int? ProductorId { get; set; }

    public string NombreCompleto => $"{Nombres} {Apellidos}";
}
