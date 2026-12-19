$(function () {
    var esc = chacra.esc;

    function zonasChecks(zonas) {
        var h = '';
        $.each(zonas, function (_, z) {
            h += '<div class="form-check"><input class="form-check-input zona-chk" type="checkbox" id="z' + z.id + '" value="' + z.id + '" />' +
                 '<label class="form-check-label" for="z' + z.id + '">' + esc(z.nombre) + '</label></div>';
        });
        $('#zonasBox').html(h || '<small class="text-muted">No hay zonas activas. Regístralas en el módulo Zonas.</small>');
    }

    $.getJSON('/Productores/Combos').done(function (c) {
        var h = '<option value="">Todas las zonas</option>';
        $.each(c.zonas, function (_, z) { h += '<option value="' + z.id + '">' + esc(z.nombre) + '</option>'; });
        $('#fZona').html(h);
        zonasChecks(c.zonas);
        iniciar();
    }).fail(chacra.fail);

    function iniciar() {
        chacra.crud({
            urls: { listar: '/Productores/Listar', obtener: '/Productores/Obtener', guardar: '/Productores/Guardar', estado: '/Productores/CambiarEstado' },
            tbody: '#tbl', info: '#tblInfo', pager: '#tblPager', modal: '#mdlForm', form: '#frm',
            colspan: 7, idField: 'productorId',
            filters: { Q: '#fQ', ZonaId: '#fZona', Activo: '#fEstado' },
            titleNew: 'Productor', titleEdit: 'Editar productor',
            row: function (p) {
                return '<tr><td><div class="fw-semibold">' + esc(p.nombreChacra) + '</div></td>' +
                    '<td>' + esc(p.responsable) + '<br /><small class="text-muted">' + esc(p.email) + '</small></td>' +
                    '<td>' + esc(p.ubicacion) + '</td>' +
                    '<td>' + (p.zonas ? esc(p.zonas) : '<span class="text-muted">Sin zonas asignadas</span>') + '</td>' +
                    '<td>' + p.totalProductos + '</td><td>' + chacra.badge(p.activo) + '</td>' +
                    chacra.actions([
                        chacra.btn('edit', p.productorId, 'pencil', 'Editar perfil y zonas'),
                        chacra.btn('toggle', p.productorId, p.activo ? 'toggle-on' : 'toggle-off', p.activo ? 'Desactivar' : 'Activar', p.activo ? 'btn-outline-success' : 'btn-outline-secondary')
                    ]) + '</tr>';
            },
            fill: function (p) {
                $('#productorId').val(p.productorId);
                $('#nombreChacra').val(p.nombreChacra);
                $('#ubicacion').val(p.ubicacion);
                $('#descripcion').val(p.descripcion || '');
                $('#activo').prop('checked', p.activo);
                var ids = p.zonasIds ? String(p.zonasIds).split(',') : [];
                $('.zona-chk').each(function () { $(this).prop('checked', ids.indexOf(String($(this).val())) >= 0); });
            },
            read: function () {
                return {
                    productorId: parseInt($('#productorId').val(), 10),
                    nombreChacra: $.trim($('#nombreChacra').val()),
                    ubicacion: $.trim($('#ubicacion').val()),
                    descripcion: $.trim($('#descripcion').val()) || null,
                    activo: $('#activo').is(':checked'),
                    zonasIds: $('.zona-chk:checked').map(function () { return parseInt($(this).val(), 10); }).get()
                };
            }
        });
    }
});
