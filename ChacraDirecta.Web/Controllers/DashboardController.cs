using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Web.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly IDashboardService _svc;
    private readonly ICurrentUser _user;

    public DashboardController(IDashboardService svc, ICurrentUser user)
    {
        _svc = svc;
        _user = user;
    }

    
    public IActionResult Index()
    {
        if (User.IsInRole(Roles.Administrador)) return RedirectToAction(nameof(Admin));
        if (User.IsInRole(Roles.Productor)) return RedirectToAction(nameof(Productor));
        return RedirectToAction(nameof(Cliente));
    }

    [Authorize(Roles = Roles.Administrador)]
    public async Task<IActionResult> Admin() => View(await _svc.AdminAsync());

    [Authorize(Roles = Roles.Productor)]
    public async Task<IActionResult> Productor()
    {
        if (_user.ProductorId is not int id) return RedirectToAction("AccessDenied", "Account");
        return View(await _svc.ProductorAsync(id));
    }

    
    [Authorize(Roles = Roles.Cliente)]
    public IActionResult Cliente() => RedirectToAction("Index", "Catalogo");
}
