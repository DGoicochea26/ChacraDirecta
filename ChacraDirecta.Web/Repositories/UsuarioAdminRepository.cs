using ChacraDirecta.Web.Data;
using ChacraDirecta.Web.Models;

namespace ChacraDirecta.Web.Repositories;

public interface IUsuarioAdminRepository
{
    Task<PagedResult<UsuarioAdminItem>> ListarAsync(UsuarioAdminFiltro f);
    Task<UsuarioAdminItem?> ObtenerAsync(int id);
    Task<int> GuardarAsync(UsuarioAdminRequest r, string? passwordHash, int actorId);
    Task CambiarEstadoAsync(int id, bool activo, int actorId);
    Task EliminarAsync(int id, int actorId);
    Task<IReadOnlyList<ComboItem>> RolesAsync();
}

public class UsuarioAdminRepository : RepositoryBase, IUsuarioAdminRepository
{
    public UsuarioAdminRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<PagedResult<UsuarioAdminItem>> ListarAsync(UsuarioAdminFiltro f) =>
        PagedAsync<UsuarioAdminItem>("dbo.usp_UsuarioAdmin_Listar",
            new { Buscar = f.Q, f.RolId, f.Activo, Pagina = f.Page, TamPagina = f.PageSize }, f.Page, f.PageSize);

    public Task<UsuarioAdminItem?> ObtenerAsync(int id) =>
        FirstAsync<UsuarioAdminItem>("dbo.usp_UsuarioAdmin_Obtener", new { UsuarioId = id });

    public Task<int> GuardarAsync(UsuarioAdminRequest r, string? passwordHash, int actorId) =>
        ScalarIdAsync("dbo.usp_UsuarioAdmin_Guardar", new
        {
            r.UsuarioId, r.RolId, r.Nombres, r.Apellidos, r.Email, PasswordHash = passwordHash,
            r.Telefono, r.Activo, r.NombreChacra, r.Ubicacion, r.DescripcionChacra,
            ZonasIds = string.Join(",", r.ZonasIds.Distinct()), ActorId = actorId
        });

    public Task CambiarEstadoAsync(int id, bool activo, int actorId) =>
        ExecAsync("dbo.usp_UsuarioAdmin_CambiarEstado", new { UsuarioId = id, Activo = activo, ActorId = actorId });

    public Task EliminarAsync(int id, int actorId) =>
        ExecAsync("dbo.usp_UsuarioAdmin_Eliminar", new { UsuarioId = id, ActorId = actorId });

    public Task<IReadOnlyList<ComboItem>> RolesAsync() =>
        ListAsync<ComboItem>("dbo.usp_Rol_Listar");
}
