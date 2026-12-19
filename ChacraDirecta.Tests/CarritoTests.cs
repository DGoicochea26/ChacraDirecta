using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;

namespace ChacraDirecta.Tests;

public class CarritoModelTests
{
    [Fact]
    public void Subtotal_suma_los_importes_de_cada_linea()
    {
        var m = new CarritoModel
        {
            Lineas =
            {
                new CarritoLinea { Cantidad = 2.5m, PrecioUnitario = 3.20m },   
                new CarritoLinea { Cantidad = 3m, PrecioUnitario = 1.50m }      
            }
        };
        Assert.Equal(12.50m, m.Subtotal);
        Assert.Equal(2, m.TotalItems);
    }

    [Fact]
    public void El_importe_de_la_linea_es_cantidad_por_precio()
    {
        Assert.Equal(7.50m, new CarritoLinea { Cantidad = 3m, PrecioUnitario = 2.50m }.Importe);
    }

    [Fact]
    public void Un_carrito_vacio_no_se_puede_confirmar()
    {
        Assert.False(new CarritoModel().PuedeConfirmar);
    }

    [Fact]
    public void Un_producto_con_problema_impide_confirmar()
    {
        var m = new CarritoModel { Lineas = { new CarritoLinea { Cantidad = 1, PrecioUnitario = 1, Problema = "Producto agotado." } } };
        Assert.True(m.TieneProblemas);
        Assert.False(m.PuedeConfirmar);
    }

    [Fact]
    public void Un_carrito_sin_problemas_se_puede_confirmar()
    {
        var m = new CarritoModel { Lineas = { new CarritoLinea { Cantidad = 1, PrecioUnitario = 1 } } };
        Assert.True(m.PuedeConfirmar);
    }

    [Theory]
    [InlineData("kg", false)]
    [InlineData("litro", false)]
    [InlineData("KG", false)]
    [InlineData("unidad", true)]
    [InlineData("saco", true)]
    [InlineData("caja", true)]
    [InlineData("atado", true)]
    public void Solo_kg_y_litro_admiten_decimales(string unidad, bool entera)
    {
        Assert.Equal(entera, Unidades.EsEntera(unidad));
    }
}

public class CarritoServiceTests
{
    private static ConfirmarCompraRequest SolicitudValida(int diasEntrega = 2) => new()
    {
        ZonaId = 1,
        DireccionEntrega = "Av. Los Olivos 123",
        FechaEntrega = DateTime.Today.AddDays(diasEntrega),
        ClaveIdempotencia = Guid.NewGuid()
    };

    private static CarritoLinea Linea(string? problema = null) =>
        new() { LoteId = 1, Producto = "Tomate", Cantidad = 2, PrecioUnitario = 4, Problema = problema };

    [Fact]
    public async Task El_carrito_se_consulta_siempre_con_el_id_del_usuario_autenticado()
    {
        var repo = new FakeCarritoRepo();
        var svc = new CarritoService(repo, FakeUser.Cliente(42));
        await svc.ObtenerAsync();
        Assert.Equal(42, repo.UltimoClienteLeido);
    }

    [Fact]
    public async Task Sin_sesion_no_se_puede_consultar_el_carrito()
    {
        var svc = new CarritoService(new FakeCarritoRepo(), new FakeUser { UsuarioId = 0 });
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => svc.ObtenerAsync());
    }

    [Fact]
    public async Task Agregar_usa_el_cliente_de_la_sesion()
    {
        var repo = new FakeCarritoRepo();
        var res = await new CarritoService(repo, FakeUser.Cliente(9)).AgregarAsync(new CarritoCantidadRequest { LoteId = 3, Cantidad = 2 });
        Assert.True(res.Ok);
        Assert.Equal(9, repo.UltimoClienteAgregado);
    }

    [Fact]
    public async Task Agregar_una_cantidad_cero_se_rechaza_sin_tocar_la_base()
    {
        var repo = new FakeCarritoRepo();
        var res = await new CarritoService(repo, FakeUser.Cliente()).AgregarAsync(new CarritoCantidadRequest { LoteId = 3, Cantidad = 0 });
        Assert.False(res.Ok);
        Assert.Equal(0, repo.Agregados);
    }

    [Fact]
    public async Task Modificar_cantidad_a_cero_se_rechaza()
    {
        var repo = new FakeCarritoRepo();
        var res = await new CarritoService(repo, FakeUser.Cliente()).ActualizarCantidadAsync(new CarritoCantidadRequest { LoteId = 3, Cantidad = 0 });
        Assert.False(res.Ok);
        Assert.Null(repo.UltimoClienteActualizado);
    }

    [Fact]
    public async Task Modificar_y_quitar_operan_sobre_el_carrito_del_usuario()
    {
        var repo = new FakeCarritoRepo();
        var svc = new CarritoService(repo, FakeUser.Cliente(5));
        Assert.True((await svc.ActualizarCantidadAsync(new CarritoCantidadRequest { LoteId = 3, Cantidad = 4 })).Ok);
        Assert.True((await svc.QuitarAsync(3)).Ok);
        Assert.Equal(5, repo.UltimoClienteActualizado);
        Assert.Equal(5, repo.UltimoClienteQuitado);
    }

    [Fact]
    public async Task No_se_confirma_un_pedido_vacio()
    {
        var repo = new FakeCarritoRepo();
        var res = await new CarritoService(repo, FakeUser.Cliente()).ConfirmarAsync(SolicitudValida());
        Assert.False(res.Ok);
        Assert.Equal(0, repo.Confirmaciones);
    }

    [Fact]
    public async Task No_se_confirma_si_hay_productos_no_disponibles()
    {
        var repo = new FakeCarritoRepo { Lineas = { Linea(), Linea("Stock insuficiente.") } };
        var res = await new CarritoService(repo, FakeUser.Cliente()).ConfirmarAsync(SolicitudValida());
        Assert.False(res.Ok);
        Assert.Equal(0, repo.Confirmaciones);
    }

    [Theory]
    [InlineData(0)]    
    [InlineData(15)]   
    [InlineData(-1)]   
    public async Task La_fecha_de_entrega_debe_estar_entre_manana_y_14_dias(int dias)
    {
        var repo = new FakeCarritoRepo { Lineas = { Linea() } };
        var res = await new CarritoService(repo, FakeUser.Cliente()).ConfirmarAsync(SolicitudValida(dias));
        Assert.False(res.Ok);
        Assert.Equal(0, repo.Confirmaciones);
    }

    [Fact]
    public async Task Una_solicitud_valida_confirma_a_nombre_del_usuario_de_la_sesion()
    {
        var repo = new FakeCarritoRepo { Lineas = { Linea() } };
        var res = await new CarritoService(repo, FakeUser.Cliente(33)).ConfirmarAsync(SolicitudValida());
        Assert.True(res.Ok);
        Assert.Equal("CD-TEST-000001", res.Data!.Codigo);
        Assert.Equal(33, repo.UltimoClienteConfirmado);
        Assert.Equal(1, repo.Confirmaciones);
    }

    [Fact]
    public async Task Un_reenvio_de_la_misma_solicitud_se_informa_como_repetido()
    {
        var repo = new FakeCarritoRepo { Lineas = { Linea() }, Respuesta = new CompraConfirmada { CompraId = 1, Codigo = "CD-X", Repetida = true } };
        var res = await new CarritoService(repo, FakeUser.Cliente()).ConfirmarAsync(SolicitudValida());
        Assert.True(res.Ok);
        Assert.Contains("ya estaba registrado", res.Message);
    }
}
