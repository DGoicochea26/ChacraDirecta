using System.Data;
using ChacraDirecta.Web.Data;
using ChacraDirecta.Web.Models;
using Dapper;

namespace ChacraDirecta.Web.Repositories;

public interface IUsuarioRepository
{
    Task<Usuario?> ObtenerPorEmailAsync(string email);
    Task<int> RegistrarClienteAsync(string nombres, string apellidos, string email, string passwordHash, string? telefono);
}

public class UsuarioRepository : IUsuarioRepository
{
    private readonly IDbConnectionFactory _factory;
    public UsuarioRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<Usuario?> ObtenerPorEmailAsync(string email)
    {
        using var cn = _factory.Create();
        return await cn.QueryFirstOrDefaultAsync<Usuario>(
            "dbo.usp_Usuario_ObtenerPorEmail", new { Email = email },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<int> RegistrarClienteAsync(string nombres, string apellidos, string email, string passwordHash, string? telefono)
    {
        using var cn = _factory.Create();
        return await cn.ExecuteScalarAsync<int>(
            "dbo.usp_Cliente_Registrar",
            new { Nombres = nombres, Apellidos = apellidos, Email = email, PasswordHash = passwordHash, Telefono = telefono },
            commandType: CommandType.StoredProcedure);
    }
}
