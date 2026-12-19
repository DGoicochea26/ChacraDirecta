$(function () {
    var esc = chacra.esc, esAdmin = !!(window.PAGE && window.PAGE.esAdmin), list = null;
    var siguiente = { 'Pendiente': ['Aceptado', 'Aceptar', 'check2', 'btn-outline-success'],
                      'Aceptado': ['Preparado', 'Marcar preparado', 'box-seam', 'btn-outline-primary'],
                      'Preparado': ['Entregado', 'Marcar entregado', 'truck', 'btn-outline-success'] };
    var etiquetas = { 'Aceptado': 'Aceptar pedido', 'Rechazado': 'Rechazar', 'Preparado': 'Marcar como preparado',
                      'Entregado': 'Marcar como entregado', 'Cancelado': 'Cancelar pedido' };
    var mDet = bootstrap.Modal.getOrCreateInstance($('#mdlPedido')[0]);
    var mMot = bootstrap.Modal.getOrCreateInstance($('#mdlMotivo')[0]);

    function kpis() {
        var p = {};
        if ($('#fDesde').val()) p.desde = $('#fDesde').val();
        if ($('#fHasta').val()) p.hasta = $('#fHasta').val();
        $.getJSON('/Pedidos/Resumen', p).done(function (r) {
            $('#kPend').text(r.pendientes); $('#kProc').text(r.enProceso); $('#kEnt').text(r.entregados);
            $('#kCer').text(r.cerrados); $('#kImp').text(chacra.money(r.importeVendido));
            if ($('#pedBadge').length) $('#pedBadge').text(r.pendientes).toggleClass('d-none', !r.pendientes);
        });
    }

    function refrescar() { if (list) list.reload(); kpis(); }

    
    function abrirDetalle(id) {
        $('#pedBody').html('<div class="text-center py-5"><span class="spinner-border text-success"></span></div>');
        $('#pedFooter').empty();
        mDet.show();
        $.getJSON('/Pedidos/Detalle', { id: id }).done(function (d) { pintar(d); })
            .fail(function (xhr) { mDet.hide(); chacra.fail(xhr); });
    }

    function pintar(d) {
        var c = d.cabecera;
        $('#mdlPedido .modal-title').html('Pedido ' + esc(c.codigo) + ' ' + chacra.estadoPedido(c.estado));
        var h = '<div class="row g-3 mb-3"><div class="col-md-6"><small class="text-muted d-block">Cliente</small><strong>' + esc(c.cliente) + '</strong><br />' +
            '<small>' + esc(c.clienteEmail) + (c.clienteTelefono ? ' · ' + esc(c.clienteTelefono) : '') + '</small></div>' +
            '<div class="col-md-6"><small class="text-muted d-block">Productor</small><strong>' + esc(c.productor) + '</strong><br /><small>Compra ' + esc(c.compraCodigo) + '</small></div>' +
            '<div class="col-md-6"><small class="text-muted d-block">Entrega</small>' + chacra.date(c.fechaEntrega) + ' · ' + esc(c.zona) + '</div>' +
            '<div class="col-md-6"><small class="text-muted d-block">Dirección</small>' + esc(c.direccionEntrega) + '</div>' +
            '<div class="col-md-6"><small class="text-muted d-block">Pago</small>' + chacra.estadoPago(c.estadoPago) + '</div></div>';
        if (d.avisoPago)
            h += '<div class="alert alert-warning py-2 small"><i class="bi bi-exclamation-triangle"></i> ' + esc(d.avisoPago) + '</div>';
        if ((c.estado === 'Rechazado' || c.estado === 'Cancelado') && c.motivo)
            h += '<div class="alert alert-danger py-2 small"><strong>Motivo:</strong> ' + esc(c.motivo) + '</div>';
        h += '<div class="table-responsive"><table class="table table-modern table-sm align-middle"><thead><tr><th>Producto</th><th>Cosecha</th><th class="text-end">Cantidad</th><th class="text-end">Precio</th><th class="text-end">Importe</th></tr></thead><tbody>';
        $.each(d.lineas, function (_, l) {
            h += '<tr><td class="fw-semibold">' + esc(l.producto) + '</td><td>' + chacra.date(l.fechaCosecha) + '</td><td class="text-end">' + chacra.num(l.cantidad) + ' ' + esc(l.unidadMedida) +
                 '</td><td class="text-end">' + chacra.money(l.precioUnitario) + '</td><td class="text-end">' + chacra.money(l.importe) + '</td></tr>';
        });
        h += '</tbody><tfoot><tr><td colspan="4" class="text-end fw-semibold">Subtotal</td><td class="text-end fw-semibold">' + chacra.money(c.subtotal) + '</td></tr></tfoot></table></div>';
        h += '<h6 class="mt-3">Historial</h6><ul class="timeline">';
        $.each(d.historial, function (_, e) {
            h += '<li><div>' + (e.estadoAnterior ? esc(e.estadoAnterior) + ' → ' : '') + '<strong>' + esc(e.estadoNuevo) + '</strong></div>' +
                 '<small class="text-muted">' + chacra.dateTime(e.fecha) + ' · ' + esc(e.usuario) + (e.motivo ? ' · ' + esc(e.motivo) : '') + '</small></li>';
        });
        h += '</ul>';
        $('#pedBody').html(h);

        var f = '';
        $.each(d.acciones, function (_, a) {
            var motivo = a === 'Rechazado' || a === 'Cancelado';
            f += '<button type="button" class="btn ' + (motivo ? 'btn-outline-danger' : 'btn-chacra') + ' btn-accion" data-estado="' + a + '" data-pedido="' + c.pedidoId + '">' + esc(etiquetas[a] || a) + '</button>';
        });
        if (!d.acciones.length) f = '<small class="text-muted me-auto">' + (esAdmin ? 'Vista de supervisión: el administrador no modifica pedidos.' : (d.avisoPago ? 'Podrás enviar el pedido cuando el administrador apruebe el pago.' : 'Este pedido ya no admite cambios.')) + '</small>';
        $('#pedFooter').html(f + '<button type="button" class="btn btn-light" data-bs-dismiss="modal">Cerrar</button>');
    }

    function cambiar(pedidoId, estado, motivo) {
        return chacra.postJson('/Pedidos/CambiarEstado', { pedidoId: pedidoId, nuevoEstado: estado, motivo: motivo || null });
    }

    $('#pedFooter').on('click', '.btn-accion', function () {
        var id = parseInt($(this).data('pedido'), 10), estado = $(this).data('estado');
        if (estado === 'Rechazado' || estado === 'Cancelado') { pedirMotivo(id, estado); return; }
        chacra.confirm({ title: etiquetas[estado], message: '¿Confirmas esta acción?', okText: 'Confirmar' }).done(function () {
            cambiar(id, estado).done(function (res) { chacra.toast(res.message, 'success'); abrirDetalle(id); refrescar(); }).fail(chacra.fail);
        });
    });

    
    function pedirMotivo(id, estado) {
        $('#motPedido').val(id); $('#motEstado').val(estado); $('#motivo').val('');
        $('#frmMotivo').removeClass('was-validated').find('.form-alert').addClass('d-none');
        $('#motivoTitulo').text(estado === 'Rechazado' ? 'Rechazar pedido' : 'Cancelar pedido');
        $('#motAviso').text('El stock de los productos se devolverá a sus lotes y el cliente verá este motivo.');
        mDet.hide(); mMot.show();
    }
    $('#frmMotivo').on('submit', function (e) {
        e.preventDefault();
        if (!this.checkValidity() || !$.trim($('#motivo').val())) { $(this).addClass('was-validated'); return; }
        var id = parseInt($('#motPedido').val(), 10), $btn = $(this).find('[type=submit]').prop('disabled', true);
        cambiar(id, $('#motEstado').val(), $.trim($('#motivo').val())).done(function (res) {
            mMot.hide(); chacra.toast(res.message, 'success'); abrirDetalle(id); refrescar();
        }).fail(function (xhr) {
            var r = xhr.responseJSON;
            if (r && r.message && xhr.status !== 401) $('#frmMotivo .form-alert').removeClass('d-none').text(r.message); else chacra.fail(xhr);
        }).always(function () { $btn.prop('disabled', false); });
    });

    
    function iniciar() {
        list = chacra.crud({
            urls: { listar: '/Pedidos/Listar' },
            tbody: '#tbl', info: '#tblInfo', pager: '#tblPager', colspan: esAdmin ? 10 : 9, idField: 'pedidoId',
            filters: esAdmin
                ? { Q: '#fQ', Estado: '#fEstado', ProductorId: '#fProductor', Desde: '#fDesde', Hasta: '#fHasta' }
                : { Q: '#fQ', Estado: '#fEstado', Desde: '#fDesde', Hasta: '#fHasta' },
            row: function (p) {
                var acts = [chacra.btn('ver', p.pedidoId, 'eye', 'Ver detalle')];
                
                if (!esAdmin && siguiente[p.estado] && !p.bloqueoPago) {
                    var s = siguiente[p.estado];
                    acts.push(chacra.btn('avanzar', p.pedidoId, s[2], s[1], s[3]));
                }
                var prod = p.productos.length > 60 ? p.productos.substring(0, 57) + '…' : p.productos;
                return '<tr><td class="fw-semibold">' + esc(p.codigo) + '</td><td>' + chacra.dateTime(p.fechaCompra) + '</td><td>' + esc(p.cliente) + '</td>' +
                    (esAdmin ? '<td>' + esc(p.productor) + '</td>' : '') +
                    '<td><small title="' + esc(p.productos) + '">' + esc(prod) + '</small></td><td>' + chacra.date(p.fechaEntrega) + '</td>' +
                    '<td>' + chacra.money(p.subtotal) + '</td><td>' + chacra.estadoPedido(p.estado) + '</td><td>' + chacra.estadoPago(p.estadoPago) + '</td>' + chacra.actions(acts) + '</tr>';
            },
            actions: {
                ver: function (p) { abrirDetalle(p.pedidoId); },
                avanzar: function (p) {
                    var s = siguiente[p.estado];
                    chacra.confirm({ title: s[1], message: 'Pedido ' + p.codigo + ': ¿confirmas esta acción?', okText: 'Confirmar' }).done(function () {
                        cambiar(p.pedidoId, s[0]).done(function (res) { chacra.toast(res.message, 'success'); refrescar(); }).fail(chacra.fail);
                    });
                }
            }
        });
        kpis();
    }

    $('#fDesde, #fHasta').on('change', kpis);
    $('[data-clear-filters]').on('click', function () { setTimeout(kpis, 0); });

    if (esAdmin) {
        $.getJSON('/Pedidos/Combos').done(function (c) {
            var h = '<option value="">Todos los productores</option>';
            $.each(c.productores, function (_, i) { h += '<option value="' + i.id + '">' + esc(i.nombre) + '</option>'; });
            $('#fProductor').html(h);
            iniciar();
        }).fail(chacra.fail);
    } else { iniciar(); }
});
