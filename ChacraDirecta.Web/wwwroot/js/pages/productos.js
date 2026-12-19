$(function () {
    var esc = chacra.esc, esAdmin = !!(window.PAGE && window.PAGE.esAdmin);

    function opts($sel, list, keepFirst) {
        var first = keepFirst ? $sel.find('option:first')[0].outerHTML : '';
        var h = first;
        $.each(list, function (_, i) { h += '<option value="' + i.id + '">' + esc(i.nombre) + '</option>'; });
        $sel.html(h);
    }

    $.getJSON('/Productos/Combos').done(function (c) {
        opts($('#fCategoria'), c.categorias, true);
        opts($('#categoriaId'), c.categorias, true);
        if (esAdmin) { opts($('#fProductor'), c.productores, true); opts($('#productorId'), c.productores, true); }
        iniciar();
    }).fail(chacra.fail);

    function iniciar() {
        chacra.crud({
            urls: { listar: '/Productos/Listar', obtener: '/Productos/Obtener', guardar: '/Productos/Guardar',
                    estado: '/Productos/CambiarEstado', eliminar: '/Productos/Eliminar' },
            tbody: '#tbl', info: '#tblInfo', pager: '#tblPager', modal: '#mdlForm', form: '#frm', btnNew: '#btnNew',
            colspan: esAdmin ? 7 : 6, idField: 'productoId',
            filters: esAdmin
                ? { Q: '#fQ', CategoriaId: '#fCategoria', ProductorId: '#fProductor', Activo: '#fEstado' }
                : { Q: '#fQ', CategoriaId: '#fCategoria', Activo: '#fEstado' },
            titleNew: 'Nuevo producto', titleEdit: 'Editar producto',
            row: function (p) {
                var img = p.imagenUrl
                    ? '<img class="thumb" src="' + esc(p.imagenUrl) + '" alt="" onerror="this.outerHTML=\'<span class=&quot;thumb&quot;><i class=&quot;bi bi-image&quot;></i></span>\'" />'
                    : '<span class="thumb"><i class="bi bi-basket"></i></span>';
                var stock = p.stockDisponible > 0
                    ? chacra.num(p.stockDisponible) + ' ' + esc(p.unidadMedida)
                    : chacra.badgeText('badge-warn', 'Sin lotes vigentes');
                return '<tr><td><div class="d-flex align-items-center gap-2">' + img +
                    '<div><div class="fw-semibold">' + esc(p.nombre) + '</div><small class="text-muted">por ' + esc(p.unidadMedida) + '</small></div></div></td>' +
                    '<td>' + esc(p.categoria) + '</td>' +
                    (esAdmin ? '<td>' + esc(p.productor) + '</td>' : '') +
                    '<td>' + (p.precioDesde == null ? '—' : chacra.money(p.precioDesde)) + '</td>' +
                    '<td>' + stock + '</td><td>' + chacra.badge(p.activo) + '</td>' +
                    chacra.actions([
                        chacra.btn('edit', p.productoId, 'pencil', 'Editar'),
                        chacra.btn('toggle', p.productoId, p.activo ? 'toggle-on' : 'toggle-off', p.activo ? 'Desactivar' : 'Activar', p.activo ? 'btn-outline-success' : 'btn-outline-secondary'),
                        chacra.btn('delete', p.productoId, 'trash', 'Eliminar', 'btn-outline-danger')
                    ]) + '</tr>';
            },
            fill: function (p, isEdit) {
                $('#productoId').val(p ? p.productoId : '');
                $('#nombre').val(p ? p.nombre : '');
                $('#unidadMedida').val(p ? p.unidadMedida : '');
                $('#descripcion').val(p && p.descripcion ? p.descripcion : '');
                $('#imagenUrl').val(p && p.imagenUrl ? p.imagenUrl : '');
                $('#activo').prop('checked', p ? p.activo : true);
                if (p && $('#categoriaId option[value="' + p.categoriaId + '"]').length === 0)
                    $('#categoriaId').append('<option value="' + p.categoriaId + '">' + esc(p.categoria) + ' (inactiva)</option>');
                $('#categoriaId').val(p ? p.categoriaId : '');
                if (esAdmin) {
                    $('#productorId').prop('disabled', !!isEdit).prop('required', !isEdit).val(p ? p.productorId : '');
                }
            },
            read: function () {
                var id = $('#productoId').val();
                return {
                    productoId: id ? parseInt(id, 10) : null,
                    productorId: esAdmin && $('#productorId').val() ? parseInt($('#productorId').val(), 10) : null,
                    categoriaId: parseInt($('#categoriaId').val(), 10) || 0,
                    nombre: $.trim($('#nombre').val()),
                    unidadMedida: $('#unidadMedida').val(),
                    descripcion: $.trim($('#descripcion').val()) || null,
                    imagenUrl: $.trim($('#imagenUrl').val()) || null,
                    activo: $('#activo').is(':checked')
                };
            },
            deleteMessage: function (p) { return '¿Eliminar el producto "' + p.nombre + '"? Solo es posible si no tiene lotes.'; }
        });
    }
});
