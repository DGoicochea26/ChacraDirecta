using System.Security.Cryptography;
using System.Text.RegularExpressions;
using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Repositories;
using Microsoft.Data.SqlClient;

namespace ChacraDirecta.Web.Services;

public interface IPagoService
{
    Task<PagedResult<PagoClienteItem>> ListarAsync(PagoClienteFiltro f);
    Task<PagoCompraModel?> DetalleCompraAsync(int compraId);
    Task<ServiceResult<PagoRegistrado>> RegistrarAsync(RegistrarPagoRequest r, ArchivoSubido? archivo);
}

public class PagoService : IPagoService
{
    private static readonly Regex Operacion = new(@"^[A-Za-z0-9\-_/\.]{4,40}$", RegexOptions.Compiled);

    private readonly IPagoRepository _repo;
    private readonly IComprobanteStorage _storage;
    private readonly ICurrentUser _user;

    public PagoService(IPagoRepository repo, IComprobanteStorage storage, ICurrentUser user)
    {
        _repo = repo;
        _storage = storage;
        _user = user;
    }

    
    private int ClienteId => _user.UsuarioId > 0 ? _user.UsuarioId : throw new UnauthorizedAccessException("Debes iniciar sesión.");

    public Task<PagedResult<PagoClienteItem>> ListarAsync(PagoClienteFiltro f)
    {
        f.Normalize();
        if (!string.IsNullOrEmpty(f.EstadoPago) && !PagoEstados.Todos.Contains(f.EstadoPago)) f.EstadoPago = null;
        return _repo.ListarAsync(ClienteId, f);
    }

    public Task<PagoCompraModel?> DetalleCompraAsync(int compraId) => _repo.DetalleCompraAsync(compraId, ClienteId);

    public async Task<ServiceResult<PagoRegistrado>> RegistrarAsync(RegistrarPagoRequest r, ArchivoSubido? archivo)
    {
        var clienteId = ClienteId;
        static ServiceResult<PagoRegistrado> Fail(string m) => ServiceResult<PagoRegistrado>.Fail(m);

        if (!MetodosPago.Todos.Contains(r.MetodoPago)) return Fail("Método de pago no válido.");
        r.NumeroOperacion = r.NumeroOperacion.Trim();
        if (!Operacion.IsMatch(r.NumeroOperacion)) return Fail("El número de operación solo admite letras, números y - _ / . (4 a 40 caracteres).");
        if (r.FechaPago is null) return Fail("Indica la fecha del pago.");
        if (r.FechaPago.Value.Date > DateTime.Today) return Fail("La fecha de pago no puede ser futura.");

        var (valido, error) = ComprobanteValidator.Validar(archivo);
        if (valido is null || archivo is null) return Fail(error ?? "Comprobante no válido.");

        
        var modelo = await _repo.DetalleCompraAsync(r.CompraId, clienteId);
        if (modelo is null) return Fail("El pedido no existe o no te pertenece.");
        if (!modelo.PuedePagar) return Fail("Este pedido no admite un nuevo comprobante en su estado actual.");

        var hash = Convert.ToHexString(SHA256.HashData(archivo.Contenido)).ToLowerInvariant();
        var guardado = await _storage.GuardarAsync(archivo.Contenido, valido.Extension);
        try
        {
            var res = await _repo.RegistrarAsync(clienteId, r, new ArchivoGuardado(
                ComprobanteValidator.LimpiarNombre(archivo.NombreOriginal), guardado, valido.ContentType,
                valido.Extension, archivo.Contenido.Length, hash));
            if (res is null) { _storage.Eliminar(guardado); return Fail("No se pudo registrar el pago."); }
            return ServiceResult<PagoRegistrado>.Success("Comprobante enviado. Será revisado por el administrador.", res);
        }
        catch (SqlException ex) when (ex.Number >= 50000 && ex.Number < 60000)
        {
            _storage.Eliminar(guardado);
            return Fail(ex.Message);
        }
        catch
        {
            _storage.Eliminar(guardado);
            throw;
        }
    }
}
