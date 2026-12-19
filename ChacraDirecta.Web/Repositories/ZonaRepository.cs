using ChacraDirecta.Web.Data;
using ChacraDirecta.Web.Models;

namespace ChacraDirecta.Web.Repositories;

public interface IZonaRepository
{
    Task<PagedResult<ZonaItem>> ListarAsync(ZonaFiltro f);
    Task<ZonaItem?> ObtenerAsync(int id);
    Task<int> GuardarAsync(ZonaRequest r);
    Task CambiarEstadoAsync(int id, bool activo);
    Task EliminarAsync(int id);
    Task<IReadOnlyList<ComboItem>> ComboAsync();
}

public class ZonaRepository : RepositoryBase, IZonaRepository
{
    public ZonaRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<PagedResult<ZonaItem>> ListarAsync(ZonaFiltro f) =>
        PagedAsync<ZonaItem>("dbo.usp_Zona_Listar",
            new { Buscar = f.Q, f.Activo, Pagina = f.Page, TamPagina = f.PageSize }, f.Page, f.PageSize);

    public Task<ZonaItem?> ObtenerAsync(int id) =>
        FirstAsync<ZonaItem>("dbo.usp_Zona_Obtener", new { ZonaId = id });

    public Task<int> GuardarAsync(ZonaRequest r) =>
        ScalarIdAsync("dbo.usp_Zona_Guardar", new { r.ZonaId, r.Nombre, r.CostoEnvio, r.Activo });

    public Task CambiarEstadoAsync(int id, bool activo) =>
        ExecAsync("dbo.usp_Zona_CambiarEstado", new { ZonaId = id, Activo = activo });

    public Task EliminarAsync(int id) =>
        ExecAsync("dbo.usp_Zona_Eliminar", new { ZonaId = id });

    public Task<IReadOnlyList<ComboItem>> ComboAsync() =>
        ListAsync<ComboItem>("dbo.usp_Zona_ListarCombo");
}
