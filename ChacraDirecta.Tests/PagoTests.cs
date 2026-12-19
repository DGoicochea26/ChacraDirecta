using System.Text;
using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;

namespace ChacraDirecta.Tests;

public class ComprobanteValidatorTests
{
    private static ArchivoSubido Archivo(string nombre, byte[] bytes, long? tamano = null) =>
        new() { NombreOriginal = nombre, Contenido = bytes, Tamano = tamano ?? bytes.Length };

    private static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.7\n1 0 obj\n");
    private static readonly byte[] Jpg = { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46 };
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00 };
    private static readonly byte[] Exe = { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00 };

    [Fact] public void Acepta_un_pdf_real() { var (v, e) = ComprobanteValidator.Validar(Archivo("voucher.pdf", Pdf)); Assert.Null(e); Assert.Equal(".pdf", v!.Extension); Assert.Equal("application/pdf", v.ContentType); }
    [Fact] public void Acepta_un_jpg_real() { var (v, e) = ComprobanteValidator.Validar(Archivo("foto.jpg", Jpg)); Assert.Null(e); Assert.Equal("image/jpeg", v!.ContentType); }
    [Fact] public void Acepta_la_extension_jpeg() { var (v, _) = ComprobanteValidator.Validar(Archivo("foto.JPEG", Jpg)); Assert.NotNull(v); Assert.Equal(".jpg", v!.Extension); }
    [Fact] public void Acepta_un_png_real() { var (v, e) = ComprobanteValidator.Validar(Archivo("captura.png", Png)); Assert.Null(e); Assert.Equal("image/png", v!.ContentType); }

    [Theory]
    [InlineData("virus.exe")]
    [InlineData("script.js")]
    [InlineData("pagina.html")]
    [InlineData("macro.docm")]
    [InlineData("sin_extension")]
    public void Rechaza_formatos_no_permitidos(string nombre) => Assert.NotNull(ComprobanteValidator.Validar(Archivo(nombre, Pdf)).Error);

    [Fact] public void Rechaza_un_ejecutable_disfrazado_de_pdf() => Assert.NotNull(ComprobanteValidator.Validar(Archivo("factura.pdf", Exe)).Error);
    [Fact] public void Rechaza_un_ejecutable_con_doble_extension() => Assert.NotNull(ComprobanteValidator.Validar(Archivo("factura.pdf.exe", Pdf)).Error);
    [Fact] public void Rechaza_un_script_disfrazado_de_imagen() => Assert.NotNull(ComprobanteValidator.Validar(Archivo("foto.png", Encoding.ASCII.GetBytes("<script>alert(1)</script>"))).Error);
    [Fact] public void Rechaza_si_la_extension_no_coincide_con_el_contenido() => Assert.NotNull(ComprobanteValidator.Validar(Archivo("foto.jpg", Png)).Error);
    [Fact] public void Rechaza_un_archivo_vacio() => Assert.NotNull(ComprobanteValidator.Validar(Archivo("a.pdf", Array.Empty<byte>())).Error);
    [Fact] public void Rechaza_si_no_hay_archivo() => Assert.NotNull(ComprobanteValidator.Validar(null).Error);
    [Fact] public void Rechaza_un_archivo_mayor_a_5_MB() => Assert.NotNull(ComprobanteValidator.Validar(Archivo("grande.pdf", Pdf, ComprobanteValidator.MaxBytes + 1)).Error);
    [Fact] public void Acepta_un_archivo_de_exactamente_5_MB() => Assert.Null(ComprobanteValidator.Validar(Archivo("justo.pdf", Pdf, ComprobanteValidator.MaxBytes)).Error);

    [Fact]
    public void El_nombre_original_se_limpia_de_rutas_y_caracteres_de_control()
    {
        Assert.Equal("voucher.pdf", ComprobanteValidator.LimpiarNombre(@"..\..\windows\voucher.pdf"));
        Assert.DoesNotContain('\n', ComprobanteValidator.LimpiarNombre("a\nb.pdf"));
    }
}

public class PagoEstadosTests
{
    [Theory]
    [InlineData("Enviado", "EnRevision")]
    [InlineData("EnRevision", "Aprobado")]
    [InlineData("EnRevision", "Rechazado")]
    public void Transiciones_permitidas(string desde, string hacia) => Assert.True(PagoEstados.PuedeTransicionar(desde, hacia));

    [Theory]
    [InlineData("Enviado", "Aprobado")]
    [InlineData("Enviado", "Rechazado")]
    [InlineData("EnRevision", "Enviado")]
    [InlineData("Aprobado", "Rechazado")]
    [InlineData("Rechazado", "Aprobado")]
    [InlineData("Pendiente", "Aprobado")]
    public void Transiciones_no_permitidas(string desde, string hacia) => Assert.False(PagoEstados.PuedeTransicionar(desde, hacia));

    [Theory]
    [InlineData("Pendiente", "Confirmada", 50, true)]
    [InlineData("Rechazado", "Confirmada", 50, true)]
    [InlineData("Enviado", "Confirmada", 50, false)]
    [InlineData("EnRevision", "Confirmada", 50, false)]
    [InlineData("Aprobado", "Entregada", 50, false)]
    [InlineData("Pendiente", "Cancelada", 50, false)]
    [InlineData("Pendiente", "Confirmada", 0, false)]
    public void Cuando_se_puede_registrar_un_pago(string estadoPago, string estadoCompra, int importe, bool esperado) =>
        Assert.Equal(esperado, PagoEstados.PuedeRegistrarPago(estadoPago, estadoCompra, importe));

    [Fact] public void Solo_el_rechazo_exige_motivo() { Assert.True(PagoEstados.RequiereMotivo("Rechazado")); Assert.False(PagoEstados.RequiereMotivo("Aprobado")); }
    [Fact] public void El_importe_no_forma_parte_del_formulario_de_pago() => Assert.Null(typeof(RegistrarPagoRequest).GetProperty("Importe"));
    [Fact] public void Las_etiquetas_corresponden_a_los_estados_pedidos() { Assert.Equal("Pendiente de pago", PagoEstados.Etiqueta("Pendiente")); Assert.Equal("Comprobante enviado", PagoEstados.Etiqueta("Enviado")); Assert.Equal("En revisión", PagoEstados.Etiqueta("EnRevision")); Assert.Equal("Pago aprobado", PagoEstados.Etiqueta("Aprobado")); Assert.Equal("Pago rechazado", PagoEstados.Etiqueta("Rechazado")); }
}

public class PagoServiceTests
{
    private static readonly byte[] Pdf = Encoding.ASCII.GetBytes("%PDF-1.7\n1 0 obj\n");

    private static RegistrarPagoRequest Solicitud() => new() { CompraId = 1, MetodoPago = "Yape", NumeroOperacion = "OP-12345", FechaPago = DateTime.Today };
    private static ArchivoSubido PdfValido() => new() { NombreOriginal = "voucher.pdf", Contenido = Pdf, Tamano = Pdf.Length };

    [Fact]
    public async Task Un_pago_valido_se_registra_a_nombre_del_cliente_de_la_sesion_y_guarda_el_archivo()
    {
        var repo = new FakePagoRepo { Compra = FakePagoRepo.ConEstado("Pendiente") };
        var storage = new FakeStorage();
        var res = await new PagoService(repo, storage, FakeUser.Cliente(8)).RegistrarAsync(Solicitud(), PdfValido());
        Assert.True(res.Ok);
        Assert.Equal(8, repo.UltimoCliente);
        Assert.Single(storage.Guardados);
        Assert.Equal(".pdf", repo.UltimoArchivo!.Extension);
        Assert.Equal(64, repo.UltimoArchivo.Hash.Length);
        Assert.Equal(storage.Guardados[0], repo.UltimoArchivo.NombreArchivo);
        Assert.Empty(storage.Eliminados);
    }

    [Fact]
    public async Task Un_comprobante_invalido_no_se_guarda_ni_se_registra()
    {
        var repo = new FakePagoRepo { Compra = FakePagoRepo.ConEstado("Pendiente") };
        var storage = new FakeStorage();
        var exe = new ArchivoSubido { NombreOriginal = "x.pdf", Contenido = new byte[] { 0x4D, 0x5A, 0, 0, 0, 0, 0, 0 }, Tamano = 8 };
        var res = await new PagoService(repo, storage, FakeUser.Cliente()).RegistrarAsync(Solicitud(), exe);
        Assert.False(res.Ok);
        Assert.Empty(storage.Guardados);
        Assert.Equal(0, repo.Registros);
    }

    [Fact]
    public async Task Sin_archivo_no_se_registra_el_pago()
    {
        var repo = new FakePagoRepo { Compra = FakePagoRepo.ConEstado("Pendiente") };
        Assert.False((await new PagoService(repo, new FakeStorage(), FakeUser.Cliente()).RegistrarAsync(Solicitud(), null)).Ok);
        Assert.Equal(0, repo.Registros);
    }

    [Theory]
    [InlineData("Enviado")]
    [InlineData("EnRevision")]
    [InlineData("Aprobado")]
    public async Task No_se_permiten_pagos_duplicados_mientras_haya_uno_vigente(string estado)
    {
        var repo = new FakePagoRepo { Compra = FakePagoRepo.ConEstado(estado) };
        var storage = new FakeStorage();
        var res = await new PagoService(repo, storage, FakeUser.Cliente()).RegistrarAsync(Solicitud(), PdfValido());
        Assert.False(res.Ok);
        Assert.Equal(0, repo.Registros);
        Assert.Empty(storage.Guardados);
    }

    [Fact]
    public async Task Tras_un_rechazo_el_cliente_puede_reenviar_el_comprobante()
    {
        var repo = new FakePagoRepo { Compra = FakePagoRepo.ConEstado("Rechazado") };
        Assert.True((await new PagoService(repo, new FakeStorage(), FakeUser.Cliente()).RegistrarAsync(Solicitud(), PdfValido())).Ok);
        Assert.Equal(1, repo.Registros);
    }

    [Fact]
    public async Task No_se_paga_un_pedido_cancelado()
    {
        var repo = new FakePagoRepo { Compra = FakePagoRepo.ConEstado("Pendiente", "Cancelada") };
        Assert.False((await new PagoService(repo, new FakeStorage(), FakeUser.Cliente()).RegistrarAsync(Solicitud(), PdfValido())).Ok);
    }

    [Fact]
    public async Task Un_pedido_ajeno_o_inexistente_se_rechaza()
    {
        var repo = new FakePagoRepo { Compra = null };   
        var res = await new PagoService(repo, new FakeStorage(), FakeUser.Cliente()).RegistrarAsync(Solicitud(), PdfValido());
        Assert.False(res.Ok);
        Assert.Equal(0, repo.Registros);
    }

    [Fact]
    public async Task Si_la_base_de_datos_falla_el_archivo_guardado_se_elimina()
    {
        var repo = new FakePagoRepo { Compra = FakePagoRepo.ConEstado("Pendiente"), ErrorAlRegistrar = new InvalidOperationException("bd caída") };
        var storage = new FakeStorage();
        await Assert.ThrowsAsync<InvalidOperationException>(() => new PagoService(repo, storage, FakeUser.Cliente()).RegistrarAsync(Solicitud(), PdfValido()));
        Assert.Equal(storage.Guardados, storage.Eliminados);
    }

    [Theory]
    [InlineData("Efectivo", "OP-12345", 0)]
    [InlineData("Yape", "ab", 0)]
    [InlineData("Yape", "OP 123 <x>", 0)]
    [InlineData("Yape", "OP-12345", 1)]    
    public async Task Los_datos_del_formulario_se_validan(string metodo, string operacion, int diasFecha)
    {
        var repo = new FakePagoRepo { Compra = FakePagoRepo.ConEstado("Pendiente") };
        var r = new RegistrarPagoRequest { CompraId = 1, MetodoPago = metodo, NumeroOperacion = operacion, FechaPago = DateTime.Today.AddDays(diasFecha) };
        Assert.False((await new PagoService(repo, new FakeStorage(), FakeUser.Cliente()).RegistrarAsync(r, PdfValido())).Ok);
        Assert.Equal(0, repo.Registros);
    }

    [Fact]
    public async Task Sin_sesion_no_se_puede_pagar()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new PagoService(new FakePagoRepo(), new FakeStorage(), new FakeUser { UsuarioId = 0 }).RegistrarAsync(Solicitud(), PdfValido()));
    }

    [Fact]
    public async Task El_detalle_de_un_pago_se_consulta_con_el_cliente_de_la_sesion()
    {
        var repo = new FakePagoRepo();
        await new PagoService(repo, new FakeStorage(), FakeUser.Cliente(15)).DetalleCompraAsync(999);
        Assert.Equal(15, repo.UltimoCliente);
    }
}

public class RevisionPagoServiceTests
{
    private static CambiarEstadoPagoRequest Cambio(string estado, string? motivo = null) => new() { PagoId = 5, NuevoEstado = estado, Motivo = motivo };

    [Fact]
    public async Task El_administrador_inicia_la_revision_y_luego_aprueba()
    {
        var repo = new FakeRevisionRepo { Detalle = FakeRevisionRepo.ConEstado("Enviado") };
        var svc = new RevisionPagoService(repo, FakeUser.Admin());
        Assert.True((await svc.CambiarEstadoAsync(Cambio("EnRevision"))).Ok);
        repo.Detalle = FakeRevisionRepo.ConEstado("EnRevision");
        Assert.True((await svc.CambiarEstadoAsync(Cambio("Aprobado"))).Ok);
        Assert.Equal(2, repo.Cambios);
        Assert.Equal(1, repo.UltimoAdmin);
    }

    [Fact]
    public async Task No_se_aprueba_un_pago_que_no_paso_por_revision()
    {
        var repo = new FakeRevisionRepo { Detalle = FakeRevisionRepo.ConEstado("Enviado") };
        Assert.False((await new RevisionPagoService(repo, FakeUser.Admin()).CambiarEstadoAsync(Cambio("Aprobado"))).Ok);
        Assert.Equal(0, repo.Cambios);
    }

    [Fact]
    public async Task Rechazar_exige_motivo()
    {
        var repo = new FakeRevisionRepo { Detalle = FakeRevisionRepo.ConEstado("EnRevision") };
        Assert.False((await new RevisionPagoService(repo, FakeUser.Admin()).CambiarEstadoAsync(Cambio("Rechazado", "  "))).Ok);
        Assert.Equal(0, repo.Cambios);
    }

    [Fact]
    public async Task Rechazar_con_motivo_es_valido()
    {
        var repo = new FakeRevisionRepo { Detalle = FakeRevisionRepo.ConEstado("EnRevision") };
        Assert.True((await new RevisionPagoService(repo, FakeUser.Admin()).CambiarEstadoAsync(Cambio("Rechazado", "Monto incorrecto"))).Ok);
        Assert.Equal("Monto incorrecto", repo.UltimoCambio!.Motivo);
    }

    [Theory]
    [InlineData("Aprobado")]
    [InlineData("Rechazado")]
    public async Task Un_pago_ya_resuelto_no_admite_cambios(string estadoActual)
    {
        var repo = new FakeRevisionRepo { Detalle = FakeRevisionRepo.ConEstado(estadoActual) };
        Assert.False((await new RevisionPagoService(repo, FakeUser.Admin()).CambiarEstadoAsync(Cambio("Aprobado"))).Ok);
        Assert.Equal(0, repo.Cambios);
    }

    [Theory]
    [InlineData("Pendiente")]
    [InlineData("Enviado")]
    [InlineData("Inexistente")]
    public async Task Los_estados_que_no_son_de_revision_se_rechazan(string estado)
    {
        var repo = new FakeRevisionRepo { Detalle = FakeRevisionRepo.ConEstado("EnRevision") };
        Assert.False((await new RevisionPagoService(repo, FakeUser.Admin()).CambiarEstadoAsync(Cambio(estado))).Ok);
        Assert.Equal(0, repo.Cambios);
    }

    [Fact]
    public async Task Un_productor_no_puede_aprobar_pagos()
    {
        var repo = new FakeRevisionRepo { Detalle = FakeRevisionRepo.ConEstado("EnRevision") };
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => new RevisionPagoService(repo, FakeUser.Productor()).CambiarEstadoAsync(Cambio("Aprobado")));
        Assert.Equal(0, repo.Cambios);
    }

    [Fact]
    public async Task Un_cliente_no_puede_aprobar_ni_listar_pagos()
    {
        var repo = new FakeRevisionRepo { Detalle = FakeRevisionRepo.ConEstado("EnRevision") };
        var svc = new RevisionPagoService(repo, FakeUser.Cliente());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => svc.CambiarEstadoAsync(Cambio("Aprobado")));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => svc.ListarAsync(new PagoRevisionFiltro()));
        Assert.Equal(0, repo.Cambios);
    }

    [Fact]
    public async Task El_detalle_ofrece_solo_las_acciones_validas_al_administrador()
    {
        var repo = new FakeRevisionRepo { Detalle = FakeRevisionRepo.ConEstado("EnRevision") };
        var d = await new RevisionPagoService(repo, FakeUser.Admin()).DetalleAsync(5);
        Assert.Equal(new[] { "Aprobado", "Rechazado" }, d!.Acciones);
    }
}

public class ComprobanteServiceTests
{
    private static ComprobanteInfo Info() => new("0123456789abcdef0123456789abcdef.pdf", "voucher.pdf", "application/pdf", ".pdf");

    [Fact]
    public async Task El_cliente_solo_consulta_comprobantes_de_sus_propias_compras()
    {
        var repo = new FakePagoRepo { Comprobante = null };   
        var res = await new ComprobanteService(repo, new FakeStorage(), FakeUser.Cliente(12)).AbrirAsync(77);
        Assert.Null(res);
        Assert.Equal(12, repo.ScopeComprobante);
    }

    [Fact]
    public async Task El_administrador_consulta_cualquier_comprobante()
    {
        var repo = new FakePagoRepo { Comprobante = Info() };
        var storage = new FakeStorage { Contenido = new MemoryStream(new byte[] { 1, 2, 3 }) };
        var res = await new ComprobanteService(repo, storage, FakeUser.Admin()).AbrirAsync(77);
        Assert.NotNull(res);
        Assert.Null(repo.ScopeComprobante);
        Assert.Equal("application/pdf", res!.ContentType);
    }

    [Fact]
    public async Task El_productor_no_puede_ver_comprobantes()
    {
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            new ComprobanteService(new FakePagoRepo { Comprobante = Info() }, new FakeStorage(), FakeUser.Productor()).AbrirAsync(1));
    }

    [Fact]
    public async Task Si_el_archivo_no_existe_en_disco_no_se_devuelve_nada()
    {
        var res = await new ComprobanteService(new FakePagoRepo { Comprobante = Info() }, new FakeStorage { Contenido = null }, FakeUser.Admin()).AbrirAsync(1);
        Assert.Null(res);
    }
}
