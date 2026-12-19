using ChacraDirecta.Web.Data;
using ChacraDirecta.Web.Models;

namespace ChacraDirecta.Web.Repositories;

public interface IDashboardRepository
{
    Task<DashboardAdminModel> AdminAsync();
    Task<DashboardProductorModel> ProductorAsync(int productorId);
}

public class DashboardRepository : RepositoryBase, IDashboardRepository
{
    public DashboardRepository(IDbConnectionFactory factory) : base(factory) { }

    public Task<DashboardAdminModel> AdminAsync() =>
        MultiAsync<DashboardAdminModel>("dbo.usp_Dashboard_Admin", null, async grid => new DashboardAdminModel
        {
            Resumen = await grid.ReadFirstAsync<AdminResumen>(),
            PorCategoria = (await grid.ReadAsync<NombreTotal>()).ToList(),
            PorRol = (await grid.ReadAsync<NombreTotal>()).ToList(),
            PorVencer = (await grid.ReadAsync<LotePorVencer>()).ToList()
        });

    public Task<DashboardProductorModel> ProductorAsync(int productorId) =>
        MultiAsync<DashboardProductorModel>("dbo.usp_Dashboard_Productor", new { ProductorId = productorId }, async grid =>
            new DashboardProductorModel
            {
                Perfil = await grid.ReadFirstOrDefaultAsync<ProductorPerfil>() ?? new ProductorPerfil(),
                Resumen = await grid.ReadFirstAsync<ProductorResumen>(),
                Zonas = (await grid.ReadAsync<ZonaInfo>()).ToList(),
                PorVencer = (await grid.ReadAsync<LotePorVencer>()).ToList(),
                Existencias = (await grid.ReadAsync<Existencia>()).ToList()
            });
}
