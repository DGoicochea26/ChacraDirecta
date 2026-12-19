$(function () {
    var esc = chacra.esc;
    chacra.crud({
        urls: { listar: '/Zonas/Listar', obtener: '/Zonas/Obtener', guardar: '/Zonas/Guardar',
                estado: '/Zonas/CambiarEstado', eliminar: '/Zonas/Eliminar' },
        tbody: '#tbl', info: '#tblInfo', pager: '#tblPager', modal: '#mdlForm', form: '#frm', btnNew: '#btnNew',
        colspan: 5, idField: 'zonaId',
        filters: { Q: '#fQ', Activo: '#fEstado' },
        titleNew: 'Nueva zona', titleEdit: 'Editar zona',
        row: function (z) {
            return '<tr><td class="fw-semibold"><i class="bi bi-geo-alt text-chacra me-1"></i>' + esc(z.nombre) + '</td>' +
                '<td>' + chacra.money(z.costoEnvio) + '</td><td>' + z.totalProductores + '</td><td>' + chacra.badge(z.activo) + '</td>' +
                chacra.actions([
                    chacra.btn('edit', z.zonaId, 'pencil', 'Editar'),
                    chacra.btn('toggle', z.zonaId, z.activo ? 'toggle-on' : 'toggle-off', z.activo ? 'Desactivar' : 'Activar', z.activo ? 'btn-outline-success' : 'btn-outline-secondary'),
                    chacra.btn('delete', z.zonaId, 'trash', 'Eliminar', 'btn-outline-danger')
                ]) + '</tr>';
        },
        fill: function (z) {
            $('#zonaId').val(z ? z.zonaId : '');
            $('#nombre').val(z ? z.nombre : '');
            $('#costoEnvio').val(z ? z.costoEnvio : '');
            $('#activo').prop('checked', z ? z.activo : true);
        },
        read: function () {
            var id = $('#zonaId').val();
            return { zonaId: id ? parseInt(id, 10) : null, nombre: $.trim($('#nombre').val()),
                     costoEnvio: parseFloat($('#costoEnvio').val()), activo: $('#activo').is(':checked') };
        },
        deleteMessage: function (z) { return '¿Eliminar la zona "' + z.nombre + '"?'; }
    });
});
