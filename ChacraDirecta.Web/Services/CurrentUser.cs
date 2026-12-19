using System.Security.Claims;
using ChacraDirecta.Web.Models;

namespace ChacraDirecta.Web.Services;

public interface ICurrentUser
{
    int UsuarioId { get; }
    string Rol { get; }
    bool IsAdmin { get; }
    int? ProductorId { get; }
    
    int? ProductorScope { get; }
}

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _http;
    public CurrentUser(IHttpContextAccessor http) => _http = http;

    private ClaimsPrincipal Principal => _http.HttpContext?.User ?? new ClaimsPrincipal();

    public int UsuarioId => int.TryParse(Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;
    public string Rol => Principal.FindFirst(ClaimTypes.Role)?.Value ?? "";
    public bool IsAdmin => Principal.IsInRole(Roles.Administrador);
    public int? ProductorId => int.TryParse(Principal.FindFirst("ProductorId")?.Value, out var id) ? id : null;

    public int? ProductorScope => IsAdmin
        ? null
        : ProductorId ?? throw new UnauthorizedAccessException("Tu cuenta no tiene un perfil de productor asociado.");
}
