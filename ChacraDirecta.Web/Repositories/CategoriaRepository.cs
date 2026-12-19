using ChacraDirecta.Web.Data;
using ChacraDirecta.Web.Models;

namespace ChacraDirecta.Web.Repositories;

public interface ICategoriaRepository
{
    Task<PagedResult<CategoriaItem>> ListarAsync(CategoriaFiltro f);
    Task<CategoriaItem?> ObtenerAsync(int id);
    Task<int> GuardarAsync(CategoriaRequest r);
    Task CambiarEstadoAsync(int id, bool activo);
    Task EliminarAsync(int id);
    Task<IReadOnlyList<ComboItem>> ComboAsync();
}

public class CategoriaRepository : RepositoryBase, ICategoriaRepository
{
    public CategoriaRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<PagedResult<CategoriaItem>> ListarAsync(CategoriaFiltro f) =>
        PagedAsync<CategoriaItem>("dbo.usp_Categoria_Listar",
            new { Buscar = f.Q, f.Activo, Pagina = f.Page, TamPagina = f.PageSize }, f.Page, f.PageSize);

    public Task<CategoriaItem?> ObtenerAsync(int id) =>
        FirstAsync<CategoriaItem>("dbo.usp_Categoria_Obtener", new { CategoriaId = id });

    public Task<int> GuardarAsync(CategoriaRequest r) =>
        ScalarIdAsync("dbo.usp_Categoria_Guardar", new { r.CategoriaId, r.Nombre, r.Activo });

    public Task CambiarEstadoAsync(int id, bool activo) =>
        ExecAsync("dbo.usp_Categoria_CambiarEstado", new { CategoriaId = id, Activo = activo });

    public Task EliminarAsync(int id) =>
        ExecAsync("dbo.usp_Categoria_Eliminar", new { CategoriaId = id });

    public Task<IReadOnlyList<ComboItem>> ComboAsync() =>
        ListAsync<ComboItem>("dbo.usp_Categoria_ListarCombo");
}
