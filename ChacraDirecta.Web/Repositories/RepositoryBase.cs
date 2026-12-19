using System.Data;
using ChacraDirecta.Web.Data;
using ChacraDirecta.Web.Models;
using Dapper;

namespace ChacraDirecta.Web.Repositories;


public abstract class RepositoryBase
{
    private readonly IDbConnectionFactory _factory;
    protected RepositoryBase(IDbConnectionFactory factory) => _factory = factory;

    protected async Task<PagedResult<T>> PagedAsync<T>(string sp, object param, int page, int size) where T : class, IPagedRow
    {
        using var cn = _factory.Create();
        var rows = (await cn.QueryAsync<T>(sp, param, commandType: CommandType.StoredProcedure)).ToList();
        return new PagedResult<T>(rows, rows.Count > 0 ? rows[0].TotalRows : 0, page, size);
    }

    protected async Task<IReadOnlyList<T>> ListAsync<T>(string sp, object? param = null)
    {
        using var cn = _factory.Create();
        return (await cn.QueryAsync<T>(sp, param, commandType: CommandType.StoredProcedure)).ToList();
    }

    protected async Task<T?> FirstAsync<T>(string sp, object? param = null) where T : class
    {
        using var cn = _factory.Create();
        return await cn.QueryFirstOrDefaultAsync<T>(sp, param, commandType: CommandType.StoredProcedure);
    }

    protected async Task<int> ScalarIdAsync(string sp, object param)
    {
        using var cn = _factory.Create();
        return await cn.ExecuteScalarAsync<int>(sp, param, commandType: CommandType.StoredProcedure);
    }

    protected async Task ExecAsync(string sp, object param)
    {
        using var cn = _factory.Create();
        await cn.ExecuteAsync(sp, param, commandType: CommandType.StoredProcedure);
    }

    protected async Task<TResult> MultiAsync<TResult>(string sp, object? param, Func<SqlMapper.GridReader, Task<TResult>> read)
    {
        using var cn = _factory.Create();
        using var grid = await cn.QueryMultipleAsync(sp, param, commandType: CommandType.StoredProcedure);
        return await read(grid);
    }
}
