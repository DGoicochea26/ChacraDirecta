$(function () {
    var esc = chacra.esc, list = null;
    var mDet = bootstrap.Modal.getOrCreateInstance($('#mdlPago')[0]);
    var mMot = bootstrap.Modal.getOrCreateInstance($('#mdlMotivo')[0]);
    var etiquetas = { 'EnRevision': 'Iniciar revisión', 'Aprobado': 'Aprobar pago', 'Rechazado': 'Rechazar pago' };

    function kpis() {
        $.getJSON('/RevisionPagos/Resumen').done(function (r) {
            $('#kEnv').text(r.enviados); $('#kRev').text(r.enRevision); $('#kApr').text(r.aprobados);
            $('#kRec').text(r.rechazados); $('#kImp').text(chacra.money(r.importeAprobado));
            var n = r.enviados + r.enRevision; $('#pagoBadge').text(n).toggleClass('d-none', !n);
        });
    }
    function refrescar() { if (list) list.reload(); kpis(); }
    function kb(n) { return n >= 1048576 ? (n / 1048576).toFixed(1) + ' MB' : Math.max(1, Math.round(n / 1024)) + ' KB'; }

    function abrir(id) {
        $('#pagoBody').html('<div class="text-center py-5"><span class="spinner-border text-success"></span></div>');
        $('#pagoFooter').empty(); mDet.show();
        $.getJSON('/RevisionPagos/Detalle', { id: id }).done(pintar).fail(function (xhr) { mDet.hide(); chacra.fail(xhr); });
    }

    function pintar(d) {
        var c = d.cabecera, url = '/Comprobantes/Ver/' + c.pagoId;
        $('#mdlPago .modal-title').html('Pago del pedido ' + esc(c.compraCodigo) + ' ' + chacra.estadoPago(c.estado));
        var vista = c.contentType === 'application/pdf'
            ? '<iframe src="' + url + '" title="Comprobante" style="width:100%;height:460px;border:1px solid #eee7d6;border-radius:10px"></iframe>'
            : '<img src="' + url + '" alt="Comprobante" class="img-fluid rounded border" />';
        var h = '<div class="row g-3"><div class="col-lg-5">' +
            '<dl class="row mb-0 small"><dt class="col-5">Cliente</dt><dd class="col-7">' + esc(c.cliente) + '<br /><span class="text-muted">' + esc(c.clienteEmail) + '</span></dd>' +
            '<dt class="col-5">Importe</dt><dd class="col-7 fw-bold">' + chacra.money(c.importe) + '</dd>' +
            '<dt class="col-5">Método</dt><dd class="col-7">' + esc(c.metodoPago) + '</dd>' +
            '<dt class="col-5">N.º operación</dt><dd class="col-7">' + esc(c.numeroOperacion) + '</dd>' +
            '<dt class="col-5">Fecha de pago</dt><dd class="col-7">' + chacra.date(c.fechaPago) + '</dd>' +
            '<dt class="col-5">Enviado</dt><dd class="col-7">' + chacra.dateTime(c.fechaRegistro) + '</dd>' +
            '<dt class="col-5">Archivo</dt><dd class="col-7">' + esc(c.nombreOriginal) + ' <span class="text-muted">(' + kb(c.tamanoBytes) + ')</span><br />' +
            '<a href="' + url + '" target="_blank" rel="noopener">Abrir</a> · <a href="' + url + '?descargar=true">Descargar</a></dd>' +
            (c.revisadoPor ? '<dt class="col-5">Revisado por</dt><dd class="col-7">' + esc(c.revisadoPor) + ' · ' + chacra.dateTime(c.fechaRevision) + '</dd>' : '') + '</dl>' +
            (c.estado === 'Rechazado' && c.motivoRechazo ? '<div class="alert alert-danger py-2 small mt-3"><strong>Motivo:</strong> ' + esc(c.motivoRechazo) + '</div>' : '') +
            '<h6 class="mt-3">Historial</h6><ul class="timeline">';
        $.each(d.historial, function (_, e) {
            h += '<li><div>' + (e.estadoAnterior ? esc(e.estadoAnterior) + ' → ' : '') + '<strong>' + esc(e.estadoNuevo) + '</strong></div><small class="text-muted">' +
                 chacra.dateTime(e.fecha) + ' · ' + esc(e.usuario) + (e.motivo ? ' · ' + esc(e.motivo) : '') + '</small></li>';
        });
        h += '</ul></div><div class="col-lg-7">' + vista + '</div></div>';
        $('#pagoBody').html(h);

        var f = '';
        $.each(d.acciones, function (_, a) {
            f += '<button type="button" class="btn ' + (a === 'Rechazado' ? 'btn-outline-danger' : 'btn-chacra') + ' btn-accion" data-estado="' + a + '" data-pago="' + c.pagoId + '">' + etiquetas[a] + '</button>';
        });
        if (!d.acciones.length) f = '<small class="text-muted me-auto">Este pago ya no admite cambios.</small>';
        $('#pagoFooter').html(f + '<button type="button" class="btn btn-light" data-bs-dismiss="modal">Cerrar</button>');
    }

    function cambiar(id, estado, motivo) {
        return chacra.postJson('/RevisionPagos/CambiarEstado', { pagoId: id, nuevoEstado: estado, motivo: motivo || null });
    }

    $('#pagoFooter').on('click', '.btn-accion', function () {
        var id = parseInt($(this).data('pago'), 10), estado = $(this).data('estado');
        if (estado === 'Rechazado') { $('#motPago').val(id); $('#motivo').val(''); $('#frmMotivo').removeClass('was-validated').find('.form-alert').addClass('d-none'); mDet.hide(); mMot.show(); return; }
        chacra.confirm({ title: etiquetas[estado], message: estado === 'Aprobado' ? 'El pedido figurará como pagado. ¿Confirmas?' : '¿Confirmas esta acción?', okText: 'Confirmar' }).done(function () {
            cambiar(id, estado).done(function (res) { chacra.toast(res.message, 'success'); abrir(id); refrescar(); }).fail(chacra.fail);
        });
    });

    $('#frmMotivo').on('submit', function (e) {
        e.preventDefault();
        if (!this.checkValidity() || !$.trim($('#motivo').val())) { $(this).addClass('was-validated'); return; }
        var id = parseInt($('#motPago').val(), 10), $btn = $(this).find('[type=submit]').prop('disabled', true);
        cambiar(id, 'Rechazado', $.trim($('#motivo').val())).done(function (res) {
            mMot.hide(); chacra.toast(res.message, 'success'); abrir(id); refrescar();
        }).fail(function (xhr) {
            var r = xhr.responseJSON;
            if (r && r.message && xhr.status !== 401) $('#frmMotivo .form-alert').removeClass('d-none').text(r.message); else chacra.fail(xhr);
        }).always(function () { $btn.prop('disabled', false); });
    });

    list = chacra.crud({
        urls: { listar: '/RevisionPagos/Listar' },
        tbody: '#tbl', info: '#tblInfo', pager: '#tblPager', colspan: 9, idField: 'pagoId',
        filters: { Q: '#fQ', Estado: '#fEstado', Desde: '#fDesde', Hasta: '#fHasta' },
        row: function (p) {
            return '<tr><td class="fw-semibold">' + esc(p.compraCodigo) + '</td><td>' + esc(p.cliente) + '</td><td>' + esc(p.metodoPago) + '</td>' +
                '<td>' + esc(p.numeroOperacion) + '</td><td>' + chacra.date(p.fechaPago) + '</td><td>' + chacra.dateTime(p.fechaRegistro) + '</td>' +
                '<td class="text-end fw-semibold">' + chacra.money(p.importe) + '</td><td>' + chacra.estadoPago(p.estado) + '</td>' +
                chacra.actions([chacra.btn('ver', p.pagoId, 'eye', 'Revisar comprobante', p.estado === 'Enviado' || p.estado === 'EnRevision' ? 'btn-outline-success' : 'btn-outline-secondary')]) + '</tr>';
        },
        actions: { ver: function (p) { abrir(p.pagoId); } }
    });
    kpis();
});
