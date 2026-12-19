$(function () {
    var esc = chacra.esc, me = parseInt((window.PAGE && window.PAGE.userId) || 0, 10), roles = [];

    function esProductor() {
        var t = $('#rolId option:selected').text();
        return t === 'Productor';
    }

    function toggleProductor() {
        var p = esProductor();
        $('#grpProductor').toggleClass('d-none', !p);
        $('#nombreChacra, #ubicacion').prop('required', p);
    }

    $.getJSON('/Usuarios/Combos').done(function (c) {
        roles = c.roles;
        var fr = '<option value="">Todos los roles</option>', fo = '<option value="">Selecciona…</option>', z = '';
        $.each(c.roles, function (_, r) { fr += '<option value="' + r.id + '">' + esc(r.nombre) + '</option>'; fo += '<option value="' + r.id + '">' + esc(r.nombre) + '</option>'; });
        $.each(c.zonas, function (_, i) {
            z += '<div class="form-check"><input class="form-check-input zona-chk" type="checkbox" id="z' + i.id + '" value="' + i.id + '" />' +
                 '<label class="form-check-label" for="z' + i.id + '">' + esc(i.nombre) + '</label></div>';
        });
        $('#fRol').html(fr); $('#rolId').html(fo);
        $('#zonasBox').html(z || '<small class="text-muted">No hay zonas activas.</small>');
        iniciar();
    }).fail(chacra.fail);

    $('#rolId').on('change', toggleProductor);

    function rolBadge(rol) {
        var cls = rol === 'Administrador' ? 'badge-bad' : (rol === 'Productor' ? 'badge-warn' : 'badge-info');
        return chacra.badgeText(cls, rol);
    }

    function iniciar() {
        chacra.crud({
            urls: { listar: '/Usuarios/Listar', obtener: '/Usuarios/Obtener', guardar: '/Usuarios/Guardar',
                    estado: '/Usuarios/CambiarEstado', eliminar: '/Usuarios/Eliminar' },
            tbody: '#tbl', info: '#tblInfo', pager: '#tblPager', modal: '#mdlForm', form: '#frm', btnNew: '#btnNew',
            colspan: 6, idField: 'usuarioId',
            filters: { Q: '#fQ', RolId: '#fRol', Activo: '#fEstado' },
            titleNew: 'Nuevo usuario', titleEdit: 'Editar usuario',
            row: function (u) {
                var propio = u.usuarioId === me;
                var acts = [chacra.btn('edit', u.usuarioId, 'pencil', 'Editar')];
                if (!propio) {
                    acts.push(chacra.btn('toggle', u.usuarioId, u.activo ? 'toggle-on' : 'toggle-off', u.activo ? 'Desactivar' : 'Activar', u.activo ? 'btn-outline-success' : 'btn-outline-secondary'));
                    acts.push(chacra.btn('delete', u.usuarioId, 'trash', 'Eliminar', 'btn-outline-danger'));
                }
                return '<tr><td><div class="fw-semibold">' + esc(u.nombres + ' ' + u.apellidos) + (propio ? ' <span class="badge badge-off">tú</span>' : '') + '</div>' +
                    '<small class="text-muted">' + esc(u.email) + '</small></td>' +
                    '<td>' + rolBadge(u.rol) + (u.nombreChacra ? '<br /><small class="text-muted">' + esc(u.nombreChacra) + '</small>' : '') + '</td>' +
                    '<td>' + esc(u.telefono || '—') + '</td><td>' + chacra.date(u.fechaRegistro) + '</td>' +
                    '<td>' + chacra.badge(u.activo) + '</td>' + chacra.actions(acts) + '</tr>';
            },
            fill: function (u, isEdit) {
                $('#usuarioId').val(u ? u.usuarioId : '');
                $('#nombres').val(u ? u.nombres : '');
                $('#apellidos').val(u ? u.apellidos : '');
                $('#email').val(u ? u.email : '');
                $('#telefono').val(u && u.telefono ? u.telefono : '');
                $('#rolId').val(u ? u.rolId : '').prop('disabled', !!(u && u.usuarioId === me));
                $('#password').val('').prop('required', !isEdit);
                $('#pwdHint').text(isEdit ? '(déjala vacía para no cambiarla)' : '');
                $('#activo').prop('checked', u ? u.activo : true).prop('disabled', !!(u && u.usuarioId === me));
                $('#nombreChacra').val(u && u.nombreChacra ? u.nombreChacra : '');
                $('#ubicacion').val(u && u.ubicacion ? u.ubicacion : '');
                $('#descripcionChacra').val(u && u.descripcionChacra ? u.descripcionChacra : '');
                var ids = u && u.zonasIds ? String(u.zonasIds).split(',') : [];
                $('.zona-chk').each(function () { $(this).prop('checked', ids.indexOf(String($(this).val())) >= 0); });
                toggleProductor();
            },
            read: function () {
                var id = $('#usuarioId').val(), p = esProductor();
                return {
                    usuarioId: id ? parseInt(id, 10) : null,
                    rolId: parseInt($('#rolId').val(), 10) || 0,
                    nombres: $.trim($('#nombres').val()),
                    apellidos: $.trim($('#apellidos').val()),
                    email: $.trim($('#email').val()),
                    telefono: $.trim($('#telefono').val()) || null,
                    password: $('#password').val() || null,
                    activo: $('#activo').is(':checked'),
                    nombreChacra: p ? $.trim($('#nombreChacra').val()) : null,
                    ubicacion: p ? $.trim($('#ubicacion').val()) : null,
                    descripcionChacra: p ? ($.trim($('#descripcionChacra').val()) || null) : null,
                    zonasIds: p ? $('.zona-chk:checked').map(function () { return parseInt($(this).val(), 10); }).get() : []
                };
            },
            deleteMessage: function (u) { return '¿Eliminar al usuario ' + u.nombres + ' ' + u.apellidos + '? Solo es posible si no tiene actividad registrada.'; }
        });
    }
});
