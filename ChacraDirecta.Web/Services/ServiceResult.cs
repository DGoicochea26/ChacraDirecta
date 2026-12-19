using Microsoft.Data.SqlClient;

namespace ChacraDirecta.Web.Services;

public record ServiceResult(bool Ok, string Message, int? Id = null)
{
    public static ServiceResult Success(string message, int? id = null) => new(true, message, id);
    public static ServiceResult Fail(string message) => new(false, message);
}

public record ServiceResult<T>(bool Ok, string Message, T? Data = default)
{
    public static ServiceResult<T> Success(string message, T data) => new(true, message, data);
    public static ServiceResult<T> Fail(string message) => new(false, message);
}





public static class SqlGuard
{
    public static async Task<ServiceResult> RunAsync(Func<Task<ServiceResult>> action)
    {
        try
        {
            return await action();
        }
        catch (SqlException ex) when (ex.Number >= 50000 && ex.Number < 60000)
        {
            return ServiceResult.Fail(ex.Message);
        }
        catch (SqlException ex) when (ex.Number is 547 or 2601 or 2627)
        {
            return ServiceResult.Fail("La operación no es válida: viola una restricción de la base de datos (duplicado o registro relacionado).");
        }
    }
}
