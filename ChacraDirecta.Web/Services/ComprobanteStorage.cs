using System.Text.RegularExpressions;

namespace ChacraDirecta.Web.Services;

public interface IComprobanteStorage
{
    Task<string> GuardarAsync(byte[] contenido, string extension);
    Stream? Abrir(string nombreArchivo);
    void Eliminar(string nombreArchivo);
}


public partial class LocalComprobanteStorage : IComprobanteStorage
{
    [GeneratedRegex(@"^[0-9a-f]{32}\.(pdf|jpg|png)$")]
    private static partial Regex NombreValido();

    private readonly string _dir;

    public LocalComprobanteStorage(IConfiguration config, IWebHostEnvironment env)
    {
        _dir = config["Pagos:CarpetaComprobantes"] is { Length: > 0 } c ? c : Path.Combine(env.ContentRootPath, "App_Data", "comprobantes");
        Directory.CreateDirectory(_dir);
    }

    public async Task<string> GuardarAsync(byte[] contenido, string extension)
    {
        var nombre = Guid.NewGuid().ToString("N") + extension;
        await File.WriteAllBytesAsync(Path.Combine(_dir, nombre), contenido);
        return nombre;
    }

    public Stream? Abrir(string nombreArchivo)
    {
        if (!NombreValido().IsMatch(nombreArchivo)) return null;   
        var ruta = Path.Combine(_dir, nombreArchivo);
        return File.Exists(ruta) ? new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read) : null;
    }

    public void Eliminar(string nombreArchivo)
    {
        if (!NombreValido().IsMatch(nombreArchivo)) return;
        var ruta = Path.Combine(_dir, nombreArchivo);
        if (File.Exists(ruta)) File.Delete(ruta);
    }
}
