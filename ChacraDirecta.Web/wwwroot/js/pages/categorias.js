$(function () {
    var esc = chacra.esc;
    chacra.crud({
        urls: { listar: '/Categorias/Listar', obtener: '/Categorias/Obtener', guardar: '/Categorias/Guardar',
                estado: '/Categorias/CambiarEstado', eliminar: '/Categorias/Eliminar' },
        tbody: '#tbl', info: '#tblInfo', pager: '#tblPager', modal: '#mdlForm', form: '#frm', btnNew: '#btnNew',
        colspan: 4, idField: 'categoriaId',
        filters: { Q: '#fQ', Activo: '#fEstado' },
        titleNew: 'Nueva categoría', titleEdit: 'Editar categoría',
        row: function (c) {
            return '<tr><td class="fw-semibold">' + esc(c.nombre) + '</td>' +
                '<td>' + c.totalProductos + '</td><td>' + chacra.badge(c.activo) + '</td>' +
                chacra.actions([
                    chacra.btn('edit', c.categoriaId, 'pencil', 'Editar'),
                    chacra.btn('toggle', c.categoriaId, c.activo ? 'toggle-on' : 'toggle-off', c.activo ? 'Desactivar' : 'Activar', c.activo ? 'btn-outline-success' : 'btn-outline-secondary'),
                    chacra.btn('delete', c.categoriaId, 'trash', 'Eliminar', 'btn-outline-danger')
                ]) + '</tr>';
        },
        fill: function (c) {
            $('#categoriaId').val(c ? c.categoriaId : '');
            $('#nombre').val(c ? c.nombre : '');
            $('#activo').prop('checked', c ? c.activo : true);
        },
        read: function () {
            var id = $('#categoriaId').val();
            return { categoriaId: id ? parseInt(id, 10) : null, nombre: $.trim($('#nombre').val()), activo: $('#activo').is(':checked') };
        },
        deleteMessage: function (c) { return '¿Eliminar la categoría "' + c.nombre + '"?'; }
    });
});
