using System.ComponentModel.DataAnnotations;

namespace ChacraDirecta.Web.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Ingresa tu correo.")]
    [EmailAddress(ErrorMessage = "Correo no válido.")]
    [Display(Name = "Correo electrónico")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Ingresa tu contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Ingresa tus nombres."), StringLength(80)]
    public string Nombres { get; set; } = "";

    [Required(ErrorMessage = "Ingresa tus apellidos."), StringLength(80)]
    public string Apellidos { get; set; } = "";

    [Required(ErrorMessage = "Ingresa tu correo."), EmailAddress(ErrorMessage = "Correo no válido."), StringLength(120)]
    public string Email { get; set; } = "";

    [RegularExpression(@"^\d{9}$", ErrorMessage = "El teléfono debe tener 9 dígitos.")]
    public string? Telefono { get; set; }

    [Required(ErrorMessage = "Crea una contraseña.")]
    [StringLength(60, MinimumLength = 8, ErrorMessage = "Mínimo 8 caracteres.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Debe incluir letras y números.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Confirma tu contraseña.")]
    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    [DataType(DataType.Password)]
    public string ConfirmarPassword { get; set; } = "";
}
