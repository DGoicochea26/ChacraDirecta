using System.Reflection;
using ChacraDirecta.Web.Controllers;
using ChacraDirecta.Web.Models;
using ChacraDirecta.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChacraDirecta.Tests;


public class PedidoReglasTests
{
    [Theory]
    [InlineData("Preparado", "Anticipado", "Pendiente", true)]
    [InlineData("Preparado", "Anticipado", "Enviado", true)]
    [InlineData("Preparado", "Anticipado", "EnRevision", true)]
    [InlineData("Preparado", "Anticipado", "Rechazado", true)]
    [InlineData("Preparado", "Anticipado", "Aprobado", false)]
    [InlineData("Entregado", "Anticipado", "Pendiente", true)]
    [InlineData("Entregado", "Anticipado", "Aprobado", false)]
    
    [InlineData("Aceptado", "Anticipado", "Pendiente", false)]
    [InlineData("Rechazado", "Anticipado", "Pendiente", false)]
    [InlineData("Cancelado", "Anticipado", "Rechazado", false)]
    
    [InlineData("Preparado", "ContraEntrega", "Pendiente", false)]
    [InlineData("Entregado", "ContraEntrega", "Pendiente", false)]
    
    [InlineData("Preparado", "Inventada", "Pendiente", true)]
    [InlineData("Preparado", "", "Pendiente", true)]
    public void El_bloqueo_por_pago_depende_del_estado_destino_la_modalidad_y_el_pago(string destino, string modalidad, string pago, bool bloqueado) =>
        Assert.Equal(bloqueado, PedidoReglas.BloqueoPorPago(destino, modalidad, pago) is not null);

    [Fact]
    public void Sin_estado_de_pago_conocido_se_considera_pendiente() =>
        Assert.NotNull(PedidoReglas.BloqueoPorPago("Preparado", "Anticipado", null));

    [Fact]
    public void Contra_entrega_esta_declarada_como_modalidad_conocida() =>
        Assert.Contains(ModalidadesPago.ContraEntrega, ModalidadesPago.Todas);

    [Theory]
    [InlineData("Aceptado", "Pendiente", true)]      
    [InlineData("Aceptado", "Aprobado", false)]
    [InlineData("Preparado", "EnRevision", true)]    
    [InlineData("Preparado", "Aprobado", false)]
    [InlineData("Pendiente", "Pendiente", false)]    
    [InlineData("Entregado", "Pendiente", false)]
    public void El_bloqueo_de_avance_solo_aplica_a_los_pasos_de_despacho(string estado, string pago, bool bloqueado) =>
        Assert.Equal(bloqueado, PedidoReglas.BloqueoDeAvance(estado, ModalidadesPago.Anticipado, pago) is not null);

    [Fact]
    public void El_estado_de_pago_del_listado_marca_si_el_avance_esta_bloqueado()
    {
        var sinPago = new PedidoItem { Estado = "Aceptado", EstadoPago = "Pendiente" };
        var conPago = new PedidoItem { Estado = "Aceptado", EstadoPago = "Aprobado" };
        Assert.NotNull(sinPago.BloqueoPago);
        Assert.Null(conPago.BloqueoPago);
    }
}


public class PedidoEnvioEntregaServiceTests
{
    private static CambiarEstadoPedidoRequest Cambio(string estado, string? motivo = null) =>
        new() { PedidoId = 10, NuevoEstado = estado, Motivo = motivo };

    private static PedidoService Svc(FakePedidoRepo repo, FakeUser? user = null) => new(repo, user ?? FakeUser.Productor(20, 5));

    [Theory]
    [InlineData("Pendiente")]
    [InlineData("Enviado")]
    [InlineData("EnRevision")]
    [InlineData("Rechazado")]
    public async Task El_productor_no_puede_enviar_si_el_pago_no_esta_aprobado(string estadoPago)
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Aceptado", estadoPago) };
        var res = await Svc(repo).CambiarEstadoAsync(Cambio("Preparado"));
        Assert.False(res.Ok);
        Assert.Contains("pago", res.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, repo.Cambios);
    }

    [Fact]
    public async Task El_productor_puede_enviar_cuando_el_administrador_aprobo_el_pago()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Aceptado", "Aprobado") };
        var res = await Svc(repo).CambiarEstadoAsync(Cambio("Preparado"));
        Assert.True(res.Ok);
        Assert.Equal(1, repo.Cambios);
        Assert.Equal("Preparado", repo.UltimoCambio!.NuevoEstado);
    }

    [Theory]
    [InlineData("Pendiente", "Pendiente")]
    [InlineData("Pendiente", "Aprobado")]
    [InlineData("Aceptado", "Pendiente")]
    [InlineData("Aceptado", "Aprobado")]     
    public async Task El_productor_no_puede_entregar_un_pedido_que_no_fue_enviado(string estadoPedido, string estadoPago)
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado(estadoPedido, estadoPago) };
        var res = await Svc(repo).CambiarEstadoAsync(Cambio("Entregado"));
        Assert.False(res.Ok);
        Assert.Contains("enviado", res.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, repo.Cambios);
    }

    [Fact]
    public async Task El_productor_entrega_un_pedido_enviado_con_pago_aprobado()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Preparado", "Aprobado") };
        var res = await Svc(repo).CambiarEstadoAsync(Cambio("Entregado"));
        Assert.True(res.Ok);
        Assert.Equal(1, repo.Cambios);
    }

    [Theory]
    [InlineData("Pendiente")]
    [InlineData("EnRevision")]
    [InlineData("Rechazado")]
    public async Task No_se_entrega_un_pedido_enviado_cuyo_pago_no_esta_aprobado(string estadoPago)
    {
        
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Preparado", estadoPago) };
        var res = await Svc(repo).CambiarEstadoAsync(Cambio("Entregado"));
        Assert.False(res.Ok);
        Assert.Equal(0, repo.Cambios);
    }

    [Fact]
    public async Task Aceptar_rechazar_y_cancelar_no_dependen_del_pago()
    {
        var aceptar = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Pendiente", "Pendiente") };
        Assert.True((await Svc(aceptar).CambiarEstadoAsync(Cambio("Aceptado"))).Ok);

        var rechazar = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Pendiente", "Pendiente") };
        Assert.True((await Svc(rechazar).CambiarEstadoAsync(Cambio("Rechazado", "Sin stock"))).Ok);

        var cancelarAceptado = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Aceptado", "Pendiente") };
        Assert.True((await Svc(cancelarAceptado).CambiarEstadoAsync(Cambio("Cancelado", "Cliente desistió"))).Ok);

        var cancelarEnviado = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Preparado", "Rechazado") };
        Assert.True((await Svc(cancelarEnviado).CambiarEstadoAsync(Cambio("Cancelado", "No se pudo entregar"))).Ok);
    }

    [Theory]
    [InlineData("Aceptado", "Preparado")]
    [InlineData("Preparado", "Entregado")]
    public async Task Contra_entrega_no_exige_pago_aprobado_para_enviar_ni_entregar(string estado, string destino)
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado(estado, "Pendiente", ModalidadesPago.ContraEntrega) };
        Assert.True((await Svc(repo).CambiarEstadoAsync(Cambio(destino))).Ok);
        Assert.Equal(1, repo.Cambios);
    }

    [Fact]
    public async Task Contra_entrega_mantiene_el_resto_de_las_transiciones()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Aceptado", "Pendiente", ModalidadesPago.ContraEntrega) };
        Assert.False((await Svc(repo).CambiarEstadoAsync(Cambio("Entregado"))).Ok);   
        Assert.Equal(0, repo.Cambios);
    }

    [Fact]
    public async Task Una_modalidad_desconocida_exige_pago_aprobado()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Aceptado", "Pendiente", "Inventada") };
        Assert.False((await Svc(repo).CambiarEstadoAsync(Cambio("Preparado"))).Ok);
        Assert.Equal(0, repo.Cambios);
    }

    [Fact]
    public async Task El_administrador_no_puede_marcar_envios_ni_entregas_aunque_el_pago_este_aprobado()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Aceptado", "Aprobado") };
        Assert.False((await Svc(repo, FakeUser.Admin()).CambiarEstadoAsync(Cambio("Preparado"))).Ok);
        repo.Detalle = FakePedidoRepo.ConEstado("Preparado", "Aprobado");
        Assert.False((await Svc(repo, FakeUser.Admin()).CambiarEstadoAsync(Cambio("Entregado"))).Ok);
        Assert.Equal(0, repo.Cambios);
    }

    [Fact]
    public async Task Un_cliente_no_puede_cambiar_estados_de_pedidos()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Aceptado", "Aprobado") };
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Svc(repo, FakeUser.Cliente()).CambiarEstadoAsync(Cambio("Preparado")));
        Assert.Equal(0, repo.Cambios);
    }
}


public class ProductorConsultaPagoTests
{
    [Fact]
    public async Task El_productor_ve_el_estado_del_pago_en_el_detalle()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Aceptado", "EnRevision") };
        var d = await new PedidoService(repo, FakeUser.Productor()).DetalleAsync(10);
        Assert.Equal("EnRevision", d!.Cabecera.EstadoPago);
    }

    [Theory]
    [InlineData("Pendiente")]
    [InlineData("Enviado")]
    [InlineData("EnRevision")]
    [InlineData("Rechazado")]
    public async Task Sin_pago_aprobado_el_detalle_no_ofrece_enviar_y_explica_el_motivo(string estadoPago)
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Aceptado", estadoPago) };
        var d = await new PedidoService(repo, FakeUser.Productor()).DetalleAsync(10);
        Assert.DoesNotContain("Preparado", d!.Acciones);
        Assert.Contains("Cancelado", d.Acciones);      
        Assert.False(string.IsNullOrWhiteSpace(d.AvisoPago));
    }

    [Fact]
    public async Task Con_pago_aprobado_el_detalle_ofrece_enviar_sin_aviso()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Aceptado", "Aprobado") };
        var d = await new PedidoService(repo, FakeUser.Productor()).DetalleAsync(10);
        Assert.Equal(new[] { "Preparado", "Cancelado" }, d!.Acciones);
        Assert.Null(d.AvisoPago);
    }

    [Fact]
    public async Task Un_pedido_enviado_sin_pago_aprobado_no_ofrece_entregar()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Preparado", "Pendiente") };
        var d = await new PedidoService(repo, FakeUser.Productor()).DetalleAsync(10);
        Assert.DoesNotContain("Entregado", d!.Acciones);
    }

    [Fact]
    public async Task El_administrador_ve_el_estado_del_pago_pero_sin_acciones_sobre_el_pedido()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Aceptado", "Aprobado") };
        var d = await new PedidoService(repo, FakeUser.Admin()).DetalleAsync(10);
        Assert.Equal("Aprobado", d!.Cabecera.EstadoPago);
        Assert.Empty(d.Acciones);
    }

    [Theory]
    [InlineData("Aprobado")]
    [InlineData("EnRevision")]
    [InlineData("Enviado")]
    [InlineData("Pendiente")]
    public async Task El_productor_no_puede_cambiar_el_pago_enviando_estados_de_pago_como_estado_del_pedido(string estadoDePago)
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Aceptado", "EnRevision") };
        var res = await new PedidoService(repo, FakeUser.Productor()).CambiarEstadoAsync(new CambiarEstadoPedidoRequest { PedidoId = 10, NuevoEstado = estadoDePago });
        Assert.False(res.Ok);
        Assert.Equal(0, repo.Cambios);
    }

    [Fact]
    public void El_servicio_de_pedidos_no_expone_ninguna_operacion_sobre_pagos()
    {
        var metodos = typeof(IPedidoService).GetMethods().Select(m => m.Name).ToList();
        Assert.DoesNotContain(metodos, n => n.Contains("Pago", StringComparison.OrdinalIgnoreCase) || n.Contains("Aprob", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("Aprobado")]
    [InlineData("Rechazado")]
    [InlineData("EnRevision")]
    public async Task Solo_el_administrador_aprueba_rechaza_o_revisa_pagos(string destino)
    {
        var estadoActual = destino == "EnRevision" ? "Enviado" : "EnRevision";
        foreach (var user in new[] { FakeUser.Productor(), FakeUser.Cliente() })
        {
            var repo = new FakeRevisionRepo { Detalle = FakeRevisionRepo.ConEstado(estadoActual) };
            var svc = new RevisionPagoService(repo, user);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                svc.CambiarEstadoAsync(new CambiarEstadoPagoRequest { PagoId = 5, NuevoEstado = destino, Motivo = "x" }));
            Assert.Equal(0, repo.Cambios);
        }
    }

    [Fact]
    public async Task El_productor_no_accede_a_la_revision_de_pagos_en_ninguna_operacion()
    {
        var svc = new RevisionPagoService(new FakeRevisionRepo { Detalle = FakeRevisionRepo.ConEstado("EnRevision") }, FakeUser.Productor());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => svc.ListarAsync(new PagoRevisionFiltro()));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => svc.ResumenAsync());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => svc.DetalleAsync(5));
    }

    [Fact]
    public async Task El_administrador_aprueba_y_rechaza_comprobantes()
    {
        var aprobar = new FakeRevisionRepo { Detalle = FakeRevisionRepo.ConEstado("EnRevision") };
        Assert.True((await new RevisionPagoService(aprobar, FakeUser.Admin()).CambiarEstadoAsync(new CambiarEstadoPagoRequest { PagoId = 5, NuevoEstado = "Aprobado" })).Ok);

        var rechazar = new FakeRevisionRepo { Detalle = FakeRevisionRepo.ConEstado("EnRevision") };
        Assert.True((await new RevisionPagoService(rechazar, FakeUser.Admin()).CambiarEstadoAsync(new CambiarEstadoPagoRequest { PagoId = 5, NuevoEstado = "Rechazado", Motivo = "Monto incorrecto" })).Ok);
    }
}


public class AutorizacionControladoresTests
{
    private static string? RolesDeclarados(MemberInfo m) => m.GetCustomAttributes<AuthorizeAttribute>(inherit: true).FirstOrDefault()?.Roles;

    private static HashSet<string> RolesDe(string? roles) =>
        (roles ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();

    [Fact]
    public void La_revision_de_pagos_es_exclusiva_del_administrador()
    {
        var t = typeof(RevisionPagosController);
        Assert.Equal(new HashSet<string> { Web.Models.Roles.Administrador }, RolesDe(RolesDeclarados(t)));
        
        foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            Assert.Null(m.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [Fact]
    public void Solo_el_productor_puede_cambiar_el_estado_de_un_pedido()
    {
        var accion = typeof(PedidosController).GetMethod(nameof(PedidosController.CambiarEstado))!;
        Assert.NotNull(accion.GetCustomAttribute<HttpPostAttribute>());
        Assert.Equal(new HashSet<string> { Web.Models.Roles.Productor }, RolesDe(RolesDeclarados(accion)));
    }

    [Fact]
    public void Los_pedidos_solo_son_accesibles_para_administrador_y_productor()
    {
        Assert.Equal(new HashSet<string> { Web.Models.Roles.Administrador, Web.Models.Roles.Productor }, RolesDe(RolesDeclarados(typeof(PedidosController))));
    }

    [Fact]
    public void El_registro_de_pagos_es_solo_para_clientes()
    {
        Assert.Equal(new HashSet<string> { Web.Models.Roles.Cliente }, RolesDe(RolesDeclarados(typeof(PagosController))));
    }

    [Fact]
    public void Los_comprobantes_no_los_ve_el_productor()
    {
        var roles = RolesDe(RolesDeclarados(typeof(ComprobantesController)));
        Assert.DoesNotContain(Web.Models.Roles.Productor, roles);
        Assert.Contains(Web.Models.Roles.Administrador, roles);
    }

    [Fact]
    public void El_controlador_de_pedidos_no_tiene_acciones_para_modificar_pagos()
    {
        var acciones = typeof(PedidosController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Select(m => m.Name).ToList();
        Assert.DoesNotContain(acciones, n => n.Contains("Pago", StringComparison.OrdinalIgnoreCase) || n.Contains("Aprob", StringComparison.OrdinalIgnoreCase));
    }
}


public class HistorialFlujoTests
{
    [Fact]
    public async Task El_cambio_de_estado_del_pedido_se_registra_con_el_usuario_y_productor_de_la_sesion()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Aceptado", "Aprobado") };
        var res = await new PedidoService(repo, FakeUser.Productor(id: 33, productorId: 8)).CambiarEstadoAsync(new CambiarEstadoPedidoRequest { PedidoId = 10, NuevoEstado = "Preparado" });
        Assert.True(res.Ok);
        Assert.Equal(33, repo.UsuarioCambio);
        Assert.Equal(8, repo.ProductorCambio);
        Assert.Equal(8, repo.ScopeDetalle);
    }

    [Fact]
    public async Task El_motivo_se_limpia_antes_de_registrarse()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Aceptado", "Pendiente") };
        await new PedidoService(repo, FakeUser.Productor()).CambiarEstadoAsync(new CambiarEstadoPedidoRequest { PedidoId = 10, NuevoEstado = "Cancelado", Motivo = "  Sin transporte  " });
        Assert.Equal("Sin transporte", repo.UltimoCambio!.Motivo);
    }

    [Fact]
    public async Task Un_cambio_bloqueado_no_llega_al_repositorio_y_por_tanto_no_deja_historial()
    {
        var repo = new FakePedidoRepo { Detalle = FakePedidoRepo.ConEstado("Aceptado", "Enviado") };
        var res = await new PedidoService(repo, FakeUser.Productor()).CambiarEstadoAsync(new CambiarEstadoPedidoRequest { PedidoId = 10, NuevoEstado = "Preparado" });
        Assert.False(res.Ok);
        Assert.Equal(0, repo.Cambios);
        Assert.Null(repo.UltimoCambio);
    }

    [Fact]
    public async Task La_revision_del_pago_se_registra_con_el_administrador_de_la_sesion_y_el_motivo()
    {
        var repo = new FakeRevisionRepo { Detalle = FakeRevisionRepo.ConEstado("EnRevision") };
        var admin = new FakeUser { UsuarioId = 4, Rol = Roles.Administrador };
        await new RevisionPagoService(repo, admin).CambiarEstadoAsync(new CambiarEstadoPagoRequest { PagoId = 5, NuevoEstado = "Rechazado", Motivo = " Monto incorrecto " });
        Assert.Equal(4, repo.UltimoAdmin);
        Assert.Equal("Monto incorrecto", repo.UltimoCambio!.Motivo);
    }
}
