using System.Text.RegularExpressions;
using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;

namespace ChacraDirecta.Web.Services;

public interface IUsuarioAdminService
{
    Task<PagedResult<UsuarioAdminItem>> ListarAsync(UsuarioAdminFiltro f);
    Task<UsuarioAdminItem?> ObtenerAsync(int id);
    Task<ServiceResult> GuardarAsync(UsuarioAdminRequest r);
    Task<ServiceResult> CambiarEstadoAsync(int id, bool activo);
    Task<ServiceResult> EliminarAsync(int id);
    Task<IReadOnlyList<ComboItem>> RolesAsync();
}

public class UsuarioAdminService : IUsuarioAdminService
{
    private static readonly Regex PasswordPolicy = new(@"^(?=.*[A-Za-z])(?=.*\d).{8,60}$", RegexOptions.Compiled);

    private readonly IUsuarioAdminRepository _repo;
    private readonly IPasswordService _passwords;
    private readonly ICurrentUser _user;

    public UsuarioAdminService(IUsuarioAdminRepository repo, IPasswordService passwords, ICurrentUser user)
    {
        _repo = repo;
        _passwords = passwords;
        _user = user;
    }

    public Task<PagedResult<UsuarioAdminItem>> ListarAsync(UsuarioAdminFiltro f) { f.Normalize(); return _repo.ListarAsync(f); }
    public Task<UsuarioAdminItem?> ObtenerAsync(int id) => _repo.ObtenerAsync(id);
    public Task<IReadOnlyList<ComboItem>> RolesAsync() => _repo.RolesAsync();

    public Task<ServiceResult> GuardarAsync(UsuarioAdminRequest r) => SqlGuard.RunAsync(async () =>
    {
        var esNuevo = r.UsuarioId is null;
        string? hash = null;

        if (esNuevo || !string.IsNullOrWhiteSpace(r.Password))
        {
            if (string.IsNullOrWhiteSpace(r.Password) || !PasswordPolicy.IsMatch(r.Password))
                return ServiceResult.Fail("La contraseña debe tener entre 8 y 60 caracteres e incluir letras y números.");
            hash = _passwords.Hash(r.Password);
        }

        r.Email = r.Email.Trim().ToLowerInvariant();
        var id = await _repo.GuardarAsync(r, hash, _user.UsuarioId);
        return ServiceResult.Success(esNuevo ? "Usuario registrado correctamente." : "Usuario actualizado correctamente.", id);
    });

    public Task<ServiceResult> CambiarEstadoAsync(int id, bool activo) => SqlGuard.RunAsync(async () =>
    {
        await _repo.CambiarEstadoAsync(id, activo, _user.UsuarioId);
        return ServiceResult.Success(activo ? "Usuario activado." : "Usuario desactivado.");
    });

    public Task<ServiceResult> EliminarAsync(int id) => SqlGuard.RunAsync(async () =>
    {
        await _repo.EliminarAsync(id, _user.UsuarioId);
        return ServiceResult.Success("Usuario eliminado.");
    });
}
