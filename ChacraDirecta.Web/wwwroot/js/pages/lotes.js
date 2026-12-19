$(function () {
    var esc = chacra.esc, esAdmin = !!(window.PAGE && window.PAGE.esAdmin);
    var estadoCls = { 'Vigente': 'badge-ok', 'Por vencer': 'badge-warn', 'Vencido': 'badge-bad', 'Agotado': 'badge-off', 'Inactivo': 'badge-off' };

    function opts($sel, list, keepFirst) {
        var h = keepFirst ? $sel.find('option:first')[0].outerHTML : '';
        $.each(list, function (_, i) { h += '<option value="' + i.id + '">' + esc(i.nombre) + '</option>'; });
        $sel.html(h);
    }

    $.getJSON('/Lotes/Combos').done(function (c) {
        opts($('#fProducto'), c.productos, true);
        opts($('#productoId'), c.productos, true);
        if (esAdmin) opts($('#fProductor'), c.productores, true);
        iniciar();
    }).fail(chacra.fail);

    
    var $mdlStock = $('#mdlStock'), mStock = bootstrap.Modal.getOrCreateInstance($mdlStock[0]), reloadFn = null;

    function ajustarEtiqueta() {
        var t = $('#stTipo').val();
        $('#stCantLabel').text(t === 'Ajuste' ? 'Nueva cantidad exacta del lote' : (t === 'Merma' ? 'Cantidad perdida' : 'Cantidad que ingresa'));
        $('#stMotivo').prop('required', t !== 'Ingreso');
    }
    $('#stTipo').on('change', ajustarEtiqueta);

    $('#frmStock').on('submit', function (e) {
        e.preventDefault();
        var $f = $(this);
        $f.find('.is-invalid').removeClass('is-invalid');
        $mdlStock.find('.form-alert').addClass('d-none');
        if (!this.checkValidity()) { $f.addClass('was-validated'); return; }
        var $btn = $f.find('[type=submit]').prop('disabled', true);
        chacra.postJson('/Lotes/AjustarStock', {
            loteId: parseInt($('#stLoteId').val(), 10), tipo: $('#stTipo').val(),
            cantidad: parseFloat($('#stCantidad').val()), motivo: $.trim($('#stMotivo').val()) || null
        }).done(function (res) {
            mStock.hide(); chacra.toast(res.message, 'success'); if (reloadFn) reloadFn();
        }).fail(function (xhr) {
            var r = xhr.responseJSON;
            if (r && r.message && xhr.status !== 401) $mdlStock.find('.form-alert').removeClass('d-none').text(r.message);
            else chacra.fail(xhr);
        }).always(function () { $btn.prop('disabled', false); });
    });

    function abrirStock(l, ctx) {
        reloadFn = ctx.reload;
        $('#frmStock').removeClass('was-validated')[0].reset();
        $mdlStock.find('.form-alert').addClass('d-none');
        $mdlStock.find('.modal-title').text('Movimiento de existencias');
        $('#stLoteId').val(l.loteId);
        $('#stProducto').text(l.producto + ' · lote del ' + chacra.date(l.fechaCosecha));
        $('#stActual').text(chacra.num(l.stockActual) + ' ' + l.unidadMedida);
        $('#stTipo').val('Ingreso'); ajustarEtiqueta();
        mStock.show();
    }

    function abrirHistorial(l) {
        var $b = $('#tblHistorial');
        $('#mdlHistorial .modal-title').text('Historial · ' + l.producto + ' (lote ' + chacra.date(l.fechaCosecha) + ')');
        $b.html('<tr><td colspan="6" class="text-center text-muted py-4"><span class="spinner-border spinner-border-sm me-2"></span>Cargando…</td></tr>');
        bootstrap.Modal.getOrCreateInstance($('#mdlHistorial')[0]).show();
        $.getJSON('/Lotes/Historial', { id: l.loteId }).done(function (rows) {
            if (!rows.length) { $b.html(chacra.emptyRow(6)); return; }
            var h = '';
            $.each(rows, function (_, m) {
                var cls = m.cantidad > 0 ? 'text-success' : (m.cantidad < 0 ? 'text-danger' : '');
                h += '<tr><td>' + chacra.dateTime(m.fecha) + '</td><td>' + esc(m.tipo) + '</td>' +
                     '<td class="text-end ' + cls + '">' + (m.cantidad > 0 ? '+' : '') + chacra.num(m.cantidad) + '</td>' +
                     '<td class="text-end">' + chacra.num(m.stockResultante) + '</td><td>' + esc(m.motivo || '—') + '</td><td>' + esc(m.usuario) + '</td></tr>';
            });
            $b.html(h);
        }).fail(function (xhr) { $b.html(chacra.emptyRow(6)); chacra.fail(xhr); });
    }

    function iniciar() {
        chacra.crud({
            urls: { listar: '/Lotes/Listar', obtener: '/Lotes/Obtener', guardar: '/Lotes/Guardar',
                    estado: '/Lotes/CambiarEstado', eliminar: '/Lotes/Eliminar' },
            tbody: '#tbl', info: '#tblInfo', pager: '#tblPager', modal: '#mdlForm', form: '#frm', btnNew: '#btnNew',
            colspan: 7, idField: 'loteId',
            filters: esAdmin
                ? { Q: '#fQ', ProductoId: '#fProducto', ProductorId: '#fProductor', Estado: '#fEstado' }
                : { Q: '#fQ', ProductoId: '#fProducto', Estado: '#fEstado' },
            titleNew: 'Nuevo lote', titleEdit: 'Editar lote',
            row: function (l) {
                return '<tr><td><div class="fw-semibold">' + esc(l.producto) + '</div>' +
                    (esAdmin ? '<small class="text-muted">' + esc(l.productor) + '</small>' : '') + '</td>' +
                    '<td>' + chacra.date(l.fechaCosecha) + '</td><td>' + chacra.date(l.fechaVencimiento) + '</td>' +
                    '<td>' + chacra.money(l.precioUnitario) + ' <small class="text-muted">/ ' + esc(l.unidadMedida) + '</small></td>' +
                    '<td><span class="fw-semibold">' + chacra.num(l.stockActual) + '</span> <small class="text-muted">de ' + chacra.num(l.stockInicial) + '</small></td>' +
                    '<td>' + chacra.badgeText(estadoCls[l.estado] || 'badge-off', l.estado) + '</td>' +
                    chacra.actions([
                        chacra.btn('edit', l.loteId, 'pencil', 'Editar datos del lote'),
                        chacra.btn('stock', l.loteId, 'arrow-left-right', 'Ingreso, merma o ajuste de stock', 'btn-outline-primary'),
                        chacra.btn('historial', l.loteId, 'clock-history', 'Ver historial'),
                        chacra.btn('toggle', l.loteId, l.activo ? 'toggle-on' : 'toggle-off', l.activo ? 'Desactivar' : 'Activar', l.activo ? 'btn-outline-success' : 'btn-outline-secondary'),
                        chacra.btn('delete', l.loteId, 'trash', 'Eliminar', 'btn-outline-danger')
                    ]) + '</tr>';
            },
            fill: function (l, isEdit) {
                var hoy = new Date(), iso = hoy.getFullYear() + '-' + ('0' + (hoy.getMonth() + 1)).slice(-2) + '-' + ('0' + hoy.getDate()).slice(-2);
                $('#loteId').val(l ? l.loteId : '');
                if (l && $('#productoId option[value="' + l.productoId + '"]').length === 0)
                    $('#productoId').append('<option value="' + l.productoId + '">' + esc(l.producto) + ' (inactivo)</option>');
                $('#productoId').prop('disabled', !!isEdit).val(l ? l.productoId : '');
                $('#fechaCosecha').attr('max', iso).val(l ? chacra.isoDate(l.fechaCosecha) : iso);
                $('#fechaVencimiento').val(l ? chacra.isoDate(l.fechaVencimiento) : '');
                $('#precioUnitario').val(l ? l.precioUnitario : '');
                $('#stock').val('').prop('required', !isEdit);
                $('#grpStock').toggle(!isEdit);
                $('#activo').prop('checked', l ? l.activo : true);
            },
            beforeValidate: function () {
                var c = $('#fechaCosecha').val(), v = $('#fechaVencimiento').val();
                $('#fechaVencimiento')[0].setCustomValidity(c && v && v < c ? 'La fecha de vencimiento debe ser igual o posterior a la cosecha.' : '');
            },
            read: function () {
                var id = $('#loteId').val(), st = $('#stock').val();
                return {
                    loteId: id ? parseInt(id, 10) : null,
                    productoId: parseInt($('#productoId').val(), 10) || 0,
                    fechaCosecha: $('#fechaCosecha').val(), fechaVencimiento: $('#fechaVencimiento').val(),
                    precioUnitario: parseFloat($('#precioUnitario').val()),
                    stock: id || st === '' ? null : parseFloat(st),
                    activo: $('#activo').is(':checked')
                };
            },
            actions: { stock: abrirStock, historial: abrirHistorial },
            deleteMessage: function (l) { return '¿Eliminar el lote de "' + l.producto + '"? Se borrará también su historial.'; }
        });
    }
});
