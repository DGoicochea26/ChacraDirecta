using ChacraDirecta.Web.Models;

namespace ChacraDirecta.Web.Services;

public record ComprobanteValido(string Extension, string ContentType);


public static class ComprobanteValidator
{
    public const int MaxBytes = 5 * 1024 * 1024;

    public static (ComprobanteValido? Valido, string? Error) Validar(ArchivoSubido? a)
    {
        if (a is null) return (null, "Adjunta el comprobante de pago.");
        if (a.Tamano <= 0) return (null, "El archivo está vacío.");
        if (a.Tamano > MaxBytes) return (null, "El archivo supera el máximo de 5 MB.");

        var nombre = Path.GetFileName(a.NombreOriginal ?? "");
        var ext = Path.GetExtension(nombre).ToLowerInvariant();
        if (ext is not (".pdf" or ".jpg" or ".jpeg" or ".png"))
            return (null, "Formato no permitido. Usa PDF, JPG o PNG.");

        var firma = Detectar(a.Contenido);
        if (firma is null) return (null, "El contenido del archivo no corresponde a un PDF, JPG o PNG válido.");

        var coincide = (firma, ext) is (".pdf", ".pdf") or (".jpg", ".jpg") or (".jpg", ".jpeg") or (".png", ".png");
        if (!coincide) return (null, "La extensión del archivo no coincide con su contenido.");

        return (new ComprobanteValido(firma, firma switch { ".pdf" => "application/pdf", ".jpg" => "image/jpeg", _ => "image/png" }), null);
    }

    
    public static string? Detectar(byte[] c)
    {
        if (c.Length >= 5 && c[0] == 0x25 && c[1] == 0x50 && c[2] == 0x44 && c[3] == 0x46 && c[4] == 0x2D) return ".pdf";
        if (c.Length >= 3 && c[0] == 0xFF && c[1] == 0xD8 && c[2] == 0xFF) return ".jpg";
        if (c.Length >= 8 && c[0] == 0x89 && c[1] == 0x50 && c[2] == 0x4E && c[3] == 0x47 && c[4] == 0x0D && c[5] == 0x0A && c[6] == 0x1A && c[7] == 0x0A) return ".png";
        return null;
    }

    
    public static string LimpiarNombre(string? nombre)
    {
        var n = Path.GetFileName(nombre ?? "comprobante");
        n = new string(n.Where(ch => !char.IsControl(ch)).ToArray()).Trim();
        if (n.Length == 0) n = "comprobante";
        return n.Length > 200 ? n[^200..] : n;
    }
}
