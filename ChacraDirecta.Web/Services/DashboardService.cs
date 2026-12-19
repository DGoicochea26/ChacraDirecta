using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;

namespace ChacraDirecta.Web.Services;

public interface IDashboardService
{
    Task<DashboardAdminModel> AdminAsync();
    Task<DashboardProductorModel> ProductorAsync(int productorId);
}

public class DashboardService : IDashboardService
{
    private readonly IDashboardRepository _repo;
    public DashboardService(IDashboardRepository repo) => _repo = repo;

    public Task<DashboardAdminModel> AdminAsync() => _repo.AdminAsync();
    public Task<DashboardProductorModel> ProductorAsync(int productorId) => _repo.ProductorAsync(productorId);
}
