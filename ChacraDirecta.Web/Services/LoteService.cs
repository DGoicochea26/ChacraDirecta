using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;

namespace ChacraDirecta.Web.Services;

public interface ILoteService
{
    Task<PagedResult<LoteItem>> ListarAsync(LoteFiltro f);
    Task<LoteItem?> ObtenerAsync(int id);
    Task<ServiceResult> GuardarAsync(LoteRequest r);
    Task<ServiceResult> AjustarStockAsync(StockRequest r);
    Task<IReadOnlyList<LoteMovimientoItem>> HistorialAsync(int id);
    Task<ServiceResult> CambiarEstadoAsync(int id, bool activo);
    Task<ServiceResult> EliminarAsync(int id);
}

public class LoteService : ILoteService
{
    private readonly ILoteRepository _repo;
    private readonly ICurrentUser _user;

    public LoteService(ILoteRepository repo, ICurrentUser user)
    {
        _repo = repo;
        _user = user;
    }

    public Task<PagedResult<LoteItem>> ListarAsync(LoteFiltro f)
    {
        f.Normalize();
        if (_user.ProductorScope is int scope) f.ProductorId = scope;
        return _repo.ListarAsync(f);
    }

    public Task<LoteItem?> ObtenerAsync(int id) => _repo.ObtenerAsync(id, _user.ProductorScope);
    public Task<IReadOnlyList<LoteMovimientoItem>> HistorialAsync(int id) => _repo.HistorialAsync(id, _user.ProductorScope);

    public Task<ServiceResult> GuardarAsync(LoteRequest r) => SqlGuard.RunAsync(async () =>
    {
        var cosecha = r.FechaCosecha!.Value.Date;
        var vence = r.FechaVencimiento!.Value.Date;
        if (cosecha.Year < 2000 || vence.Year < 2000) return ServiceResult.Fail("Las fechas no son válidas.");
        if (cosecha > DateTime.Today) return ServiceResult.Fail("La fecha de cosecha no puede ser futura.");
        if (vence < cosecha) return ServiceResult.Fail("La fecha de vencimiento no puede ser anterior a la de cosecha.");
        if (r.LoteId is null && r.Stock is null) return ServiceResult.Fail("Indica la cantidad inicial del lote.");

        r.PrecioUnitario = Math.Round(r.PrecioUnitario, 2);
        var id = await _repo.GuardarAsync(r, _user.UsuarioId, _user.ProductorScope);
        return ServiceResult.Success(r.LoteId is null ? "Lote registrado correctamente." : "Lote actualizado correctamente.", id);
    });

    public Task<ServiceResult> AjustarStockAsync(StockRequest r) => SqlGuard.RunAsync(async () =>
    {
        r.Cantidad = Math.Round(r.Cantidad, 2);
        var nuevo = await _repo.AjustarStockAsync(r, _user.UsuarioId, _user.ProductorScope);
        return ServiceResult.Success($"Existencias actualizadas. Stock actual: {nuevo:0.##}.");
    });

    public Task<ServiceResult> CambiarEstadoAsync(int id, bool activo) => SqlGuard.RunAsync(async () =>
    {
        await _repo.CambiarEstadoAsync(id, activo, _user.ProductorScope);
        return ServiceResult.Success(activo ? "Lote activado." : "Lote desactivado.");
    });

    public Task<ServiceResult> EliminarAsync(int id) => SqlGuard.RunAsync(async () =>
    {
        await _repo.EliminarAsync(id, _user.ProductorScope);
        return ServiceResult.Success("Lote eliminado.");
    });
}
