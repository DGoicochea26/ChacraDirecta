using System.Data;
using Microsoft.Data.SqlClient;

namespace ChacraDirecta.Web.Data;

public interface IDbConnectionFactory
{
    IDbConnection Create();
}

public class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("ChacraDirecta")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'ChacraDirecta'.");
    }

    public IDbConnection Create() => new SqlConnection(_connectionString);
}
