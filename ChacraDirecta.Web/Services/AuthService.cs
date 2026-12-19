using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;
using Microsoft.Data.SqlClient;

namespace ChacraDirecta.Web.Services;

public record AuthResult(bool Ok, string? Error = null, Usuario? Usuario = null);

public interface IAuthService
{
    Task<AuthResult> ValidarCredencialesAsync(string email, string password);
    Task<AuthResult> RegistrarClienteAsync(string nombres, string apellidos, string email, string password, string? telefono);
}

public class AuthService : IAuthService
{
    private readonly IUsuarioRepository _repo;
    private readonly IPasswordService _passwords;

    public AuthService(IUsuarioRepository repo, IPasswordService passwords)
    {
        _repo = repo;
        _passwords = passwords;
    }

    public async Task<AuthResult> ValidarCredencialesAsync(string email, string password)
    {
        var usuario = await _repo.ObtenerPorEmailAsync(email.Trim().ToLowerInvariant());
        
        if (usuario is null || !_passwords.Verify(password, usuario.PasswordHash))
            return new AuthResult(false, "Correo o contraseña incorrectos.");
        if (!usuario.Activo)
            return new AuthResult(false, "Tu cuenta está desactivada. Contacta al administrador.");
        return new AuthResult(true, null, usuario);
    }

    public async Task<AuthResult> RegistrarClienteAsync(string nombres, string apellidos, string email, string password, string? telefono)
    {
        try
        {
            await _repo.RegistrarClienteAsync(nombres.Trim(), apellidos.Trim(),
                email.Trim().ToLowerInvariant(), _passwords.Hash(password), telefono?.Trim());
            return new AuthResult(true);
        }
        catch (SqlException ex) when (ex.Number == 50001)
        {
            return new AuthResult(false, "Ese correo ya está registrado.");
        }
    }
}
