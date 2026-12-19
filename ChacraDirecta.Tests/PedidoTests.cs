using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;

namespace ChacraDirecta.Tests;

public class PedidoEstadosTests
{
    [Theory]
    [InlineData("Pendiente", "Aceptado")]
    [InlineData("Pendiente", "Rechazado")]
    [InlineData("Aceptado", "Preparado")]
    [InlineData("Aceptado", "Cancelado")]
    [InlineData("Preparado", "Entregado")]
    [InlineData("Preparado", "Cancelado")]
    public void Transiciones_permitidas(string desde, string hacia) =>
        Assert.True(PedidoEstados.PuedeTransicionar(desde, hacia));

    [Theory]
    [InlineData("Pendiente", "Preparado")]
    [InlineData("Pendiente", "Entregado")]
    [InlineData("Pendiente", "Cancelado")]
    [InlineData("Aceptado", "Rechazado")]
    [InlineData("Aceptado", "Entregado")]
    [InlineData("Preparado", "Aceptado")]
    [InlineData("Entregado", "Cancelado")]
    [InlineData("Rechazado", "Aceptado")]
    [InlineData("Cancelado", "Pendiente")]
    [InlineData("Inexistente", "Aceptado")]
    public void Transiciones_no_permitidas(string desde, string hacia) =>
        Assert.False(PedidoEstados.PuedeTransicionar(desde, hacia));

    [Theory]
    [InlineData("Entregado")]
    [InlineData("Rechazado")]
    [InlineData("Cancelado")]
    public void Los_estados_finales_no_tienen_siguientes(string estado) =>
        Assert.Empty(PedidoEstados.Siguientes(estado));

    [Theory]
    [InlineData("Rechazado", true)]
    [InlineData("Cancelado", true)]
    [InlineData("Aceptado", false)]
    [InlineData("Entregado", false)]
    public void Solo_el_rechazo_y_la_cancelacion_exigen_motivo(string estado, bool requiere) =>
        Assert.Equal(requiere, PedidoEstados.RequiereMotivo(estado));
}

public class PedidoServiceTests
{
    private static CambiarEstadoPedidoRequest Cambio(string estado, string? motivo = null) =>
        new() { PedidoId = 10, NuevoEstado = estado, Motivo = motivo };

    [Fact]
    public async Task El_productor_acepta_un_pedido_pendiente_propio()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Pendiente") };
        var res = await new PedidoService(repo, FakeUser.Productor(productorId: 5)).CambiarEstadoAsync(Cambio("Aceptado"));
        Assert.True(res.Ok);
        Assert.Equal(1, repo.Cambios);
        Assert.Equal(5, repo.ProductorCambio);
        Assert.Equal(5, repo.ScopeDetalle);
    }

    [Fact]
    public async Task Una_transicion_no_permitida_se_rechaza_sin_tocar_la_base()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Pendiente") };
        var res = await new PedidoService(repo, FakeUser.Productor()).CambiarEstadoAsync(Cambio("Entregado"));
        Assert.False(res.Ok);
        Assert.Equal(0, repo.Cambios);
    }

    [Theory]
    [InlineData("Rechazado")]
    [InlineData("Cancelado")]
    public async Task Rechazar_o_cancelar_exige_motivo(string estado)
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado(estado == "Rechazado" ? "Pendiente" : "Aceptado") };
        var res = await new PedidoService(repo, FakeUser.Productor()).CambiarEstadoAsync(Cambio(estado, "   "));
        Assert.False(res.Ok);
        Assert.Equal(0, repo.Cambios);
    }

    [Fact]
    public async Task Rechazar_con_motivo_es_valido()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Pendiente") };
        var res = await new PedidoService(repo, FakeUser.Productor()).CambiarEstadoAsync(Cambio("Rechazado", "Sin stock"));
        Assert.True(res.Ok);
        Assert.Equal("Sin stock", repo.UltimoCambio!.Motivo);
    }

    [Fact]
    public async Task Un_productor_no_puede_gestionar_un_pedido_ajeno()
    {
        var repo = new FakePedidoRepo { Detalle = null }; 
        var res = await new PedidoService(repo, FakeUser.Productor(productorId: 5)).CambiarEstadoAsync(Cambio("Aceptado"));
        Assert.False(res.Ok);
        Assert.Equal(0, repo.Cambios);
        Assert.Equal(5, repo.ScopeDetalle);
    }

    [Fact]
    public async Task El_administrador_no_puede_cambiar_estados()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Pendiente") };
        var res = await new PedidoService(repo, FakeUser.Admin()).CambiarEstadoAsync(Cambio("Aceptado"));
        Assert.False(res.Ok);
        Assert.Equal(0, repo.Cambios);
    }

    [Fact]
    public async Task Un_estado_inexistente_se_rechaza()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Pendiente") };
        var res = await new PedidoService(repo, FakeUser.Productor()).CambiarEstadoAsync(Cambio("Hackeado"));
        Assert.False(res.Ok);
        Assert.Equal(0, repo.Cambios);
    }

    [Fact]
    public async Task El_listado_del_productor_queda_limitado_a_su_propio_id()
    {
        var repo = new FakePedidoRepo();
        await new PedidoService(repo, FakeUser.Productor(productorId: 5)).ListarAsync(new PedidoFiltro { ProductorId = 999 });
        Assert.Equal(5, repo.UltimoFiltro!.ProductorId);
    }

    [Fact]
    public async Task El_administrador_puede_filtrar_por_cualquier_productor()
    {
        var repo = new FakePedidoRepo();
        await new PedidoService(repo, FakeUser.Admin()).ListarAsync(new PedidoFiltro { ProductorId = 3 });
        Assert.Equal(3, repo.UltimoFiltro!.ProductorId);
    }

    [Fact]
    public async Task Un_estado_de_filtro_invalido_se_ignora()
    {
        var repo = new FakePedidoRepo();
        await new PedidoService(repo, FakeUser.Admin()).ListarAsync(new PedidoFiltro { Estado = "'; DROP TABLE Pedido;--" });
        Assert.Null(repo.UltimoFiltro!.Estado);
    }

    [Fact]
    public async Task Una_cuenta_de_productor_sin_perfil_no_accede_a_pedidos()
    {
        var user = new FakeUser { Rol = Roles.Productor, ProductorId = null };
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => new PedidoService(new FakePedidoRepo(), user).ListarAsync(new PedidoFiltro()));
    }

    [Fact]
    public async Task El_detalle_ofrece_al_productor_solo_las_acciones_validas()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Pendiente") };
        var d = await new PedidoService(repo, FakeUser.Productor()).DetalleAsync(10);
        Assert.Equal(new[] { "Aceptado", "Rechazado" }, d!.Acciones);
    }

    [Fact]
    public async Task El_detalle_del_administrador_no_ofrece_acciones()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Pendiente") };
        var d = await new PedidoService(repo, FakeUser.Admin()).DetalleAsync(10);
        Assert.Empty(d!.Acciones);
        Assert.Null(repo.ScopeDetalle);
    }
}

public class MisPedidosServiceTests
{
    [Fact]
    public async Task El_historial_se_consulta_con_el_cliente_de_la_sesion()
    {
        var repo = new FakeMisPedidosRepo();
        await new MisPedidosService(repo, FakeUser.Cliente(15)).ListarAsync(new CompraFiltro());
        Assert.Equal(15, repo.ClienteListado);
    }

    [Fact]
    public async Task El_detalle_de_una_compra_se_pide_siempre_con_el_cliente_de_la_sesion()
    {
        var repo = new FakeMisPedidosRepo();
        var d = await new MisPedidosService(repo, FakeUser.Cliente(15)).DetalleAsync(999);
        Assert.Equal(15, repo.ClienteDetalle);
        Assert.Null(d); 
    }

    [Fact]
    public async Task Un_estado_de_filtro_no_valido_se_ignora()
    {
        var f = new CompraFiltro { Estado = "x" };
        await new MisPedidosService(new FakeMisPedidosRepo(), FakeUser.Cliente()).ListarAsync(f);
        Assert.Null(f.Estado);
    }
}
