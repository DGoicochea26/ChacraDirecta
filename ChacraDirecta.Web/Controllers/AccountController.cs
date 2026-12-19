using System.Security.Claims;
using ChacraDirecta.Web.Services;
using ChacraDirecta.Web.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Web.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly IAuthService _auth;
    public AccountController(IAuthService auth) => _auth = auth;

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Dashboard");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _auth.ValidarCredencialesAsync(model.Email, model.Password);
        if (!result.Ok || result.Usuario is null)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "No se pudo iniciar sesión.");
            return View(model);
        }

        var u = result.Usuario;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, u.UsuarioId.ToString()),
            new(ClaimTypes.Name, u.NombreCompleto),
            new(ClaimTypes.Email, u.Email),
            new(ClaimTypes.Role, u.Rol)
        };
        if (u.ProductorId.HasValue) claims.Add(new Claim("ProductorId", u.ProductorId.Value.ToString()));
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _auth.RegistrarClienteAsync(model.Nombres, model.Apellidos, model.Email, model.Password, model.Telefono);
        if (!result.Ok)
        {
            ModelState.AddModelError(nameof(model.Email), result.Error ?? "No se pudo registrar.");
            return View(model);
        }

        TempData["Success"] = "Cuenta creada. Ya puedes iniciar sesión.";
        return RedirectToAction(nameof(Login));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();
}
