
(function ($) {
    'use strict';
    var C = window.chacra = window.chacra || {};

    C.esc = function (s) {
        return String(s == null ? '' : s).replace(/[&<>"']/g, function (c) {
            return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c];
        });
    };
    C.money = function (n) { return n == null ? '—' : 'S/ ' + Number(n).toFixed(2); };
    C.num = function (n) { return Number(n).toLocaleString('es-PE', { maximumFractionDigits: 2 }); };
    C.isoDate = function (s) { return s ? String(s).substring(0, 10) : ''; };
    C.date = function (s) {
        if (!s) return '—';
        var p = C.isoDate(s).split('-');
        return p[2] + '/' + p[1] + '/' + p[0];
    };
    C.dateTime = function (s) { return s ? C.date(s) + ' ' + String(s).substring(11, 16) : '—'; };
    C.badge = function (activo) {
        return activo ? '<span class="badge badge-ok">Activo</span>' : '<span class="badge badge-off">Inactivo</span>';
    };
    var pedidoCls = { 'Pendiente': 'badge-warn', 'Aceptado': 'badge-info', 'Preparado': 'badge-info', 'Entregado': 'badge-ok', 'Rechazado': 'badge-bad', 'Cancelado': 'badge-bad' };
    C.estadoPedido = function (e) { return '<span class="badge ' + (pedidoCls[e] || 'badge-off') + '">' + C.esc(e) + '</span>'; };
    var compraLbl = { 'Confirmada': ['En curso', 'badge-info'], 'Entregada': ['Entregada', 'badge-ok'], 'Cancelada': ['Cancelada', 'badge-bad'] };
    C.estadoCompra = function (e) { var x = compraLbl[e] || [e, 'badge-off']; return '<span class="badge ' + x[1] + '">' + C.esc(x[0]) + '</span>'; };
    var pagoLbl = { 'Pendiente': ['Pendiente de pago', 'badge-warn'], 'Enviado': ['Comprobante enviado', 'badge-info'], 'EnRevision': ['En revisión', 'badge-info'],
                    'Aprobado': ['Pago aprobado', 'badge-ok'], 'Rechazado': ['Pago rechazado', 'badge-bad'] };
    C.estadoPago = function (e) { var x = pagoLbl[e] || [e, 'badge-off']; return '<span class="badge ' + x[1] + '">' + C.esc(x[0]) + '</span>'; };
    C.postForm = function (url, formData) {
        var token = $('input[name="__RequestVerificationToken"]').first().val();
        return $.ajax({ url: url, type: 'POST', data: formData, processData: false, contentType: false, dataType: 'json',
                        headers: token ? { 'RequestVerificationToken': token } : {} });
    };
    C.badgeText = function (cls, text) { return '<span class="badge ' + cls + '">' + C.esc(text) + '</span>'; };
    C.btn = function (action, id, icon, title, cls) {
        return '<button type="button" class="btn btn-sm btn-icon ' + (cls || 'btn-outline-secondary') +
            '" data-action="' + action + '" data-id="' + id + '" title="' + C.esc(title) + '"><i class="bi bi-' + icon + '"></i></button>';
    };
    C.actions = function (parts) { return '<td class="text-end text-nowrap">' + parts.join(' ') + '</td>'; };

    C.fail = function (xhr) {
        if (xhr && xhr.status === 401) { window.location.href = '/Account/Login'; return; }
        var msg = (xhr && xhr.responseJSON && xhr.responseJSON.message) ||
            (xhr && xhr.status === 0 ? 'No hay conexión con el servidor.' : 'Ocurrió un error inesperado.');
        C.toast(msg, 'danger');
    };

    C.confirm = function (opts) {
        var d = $.Deferred(), $m = $('#confirmModal'), done = false;
        $m.find('.confirm-title').text(opts.title || 'Confirmar');
        $m.find('.confirm-msg').text(opts.message || '');
        $m.find('.confirm-ok').text(opts.okText || 'Aceptar')
            .removeClass('btn-danger btn-chacra').addClass(opts.danger ? 'btn-danger' : 'btn-chacra');
        var modal = bootstrap.Modal.getOrCreateInstance($m[0]);
        $m.find('.confirm-ok').off('click').on('click', function () { done = true; modal.hide(); d.resolve(); });
        $m.off('hidden.bs.modal').on('hidden.bs.modal', function () { if (!done) d.reject(); });
        modal.show();
        return d.promise();
    };

    // ---- Paginación compartida ----
    C.pagerHtml = function (page, total, size) {
        var pages = Math.ceil(total / size);
        if (pages <= 1) return '';
        var from = Math.max(1, page - 2), to = Math.min(pages, page + 2), h = '';
        h += '<li class="page-item ' + (page === 1 ? 'disabled' : '') + '"><a class="page-link" href="#" data-page="' + (page - 1) + '">&laquo;</a></li>';
        if (from > 1) h += '<li class="page-item"><a class="page-link" href="#" data-page="1">1</a></li>' + (from > 2 ? '<li class="page-item disabled"><span class="page-link">…</span></li>' : '');
        for (var i = from; i <= to; i++)
            h += '<li class="page-item ' + (i === page ? 'active' : '') + '"><a class="page-link" href="#" data-page="' + i + '">' + i + '</a></li>';
        if (to < pages) h += (to < pages - 1 ? '<li class="page-item disabled"><span class="page-link">…</span></li>' : '') + '<li class="page-item"><a class="page-link" href="#" data-page="' + pages + '">' + pages + '</a></li>';
        h += '<li class="page-item ' + (page === pages ? 'disabled' : '') + '"><a class="page-link" href="#" data-page="' + (page + 1) + '">&raquo;</a></li>';
        return h;
    };
    C.bindPager = function ($ul, cb) {
        $ul.on('click', 'a[data-page]', function (e) {
            e.preventDefault();
            if ($(this).closest('.page-item').hasClass('disabled')) return;
            cb(parseInt($(this).data('page'), 10));
        });
    };
    C.infoText = function (res) {
        if (!res.total) return '';
        var from = (res.page - 1) * res.pageSize + 1;
        return 'Mostrando ' + from + '–' + (from + res.items.length - 1) + ' de ' + res.total;
    };
    C.emptyRow = function (colspan) {
        return '<tr><td colspan="' + colspan + '" class="p-0"><div class="empty-state"><i class="bi bi-inbox"></i>' +
            '<div class="fw-semibold">No se encontraron registros</div><small>Prueba con otros filtros o registra uno nuevo.</small></div></td></tr>';
    };

    // ---- Componente CRUD con tabla dinámica ----
    C.crud = function (cfg) {
        var state = { page: 1, items: {}, timer: null };
        var size = cfg.pageSize || 10;
        var $body = $(cfg.tbody), $info = $(cfg.info), $pager = $(cfg.pager);
        var $modal = $(cfg.modal), $form = $(cfg.form);
        var modal = $modal.length ? bootstrap.Modal.getOrCreateInstance($modal[0]) : null;

        $form.find('[data-error-for]').each(function () { $(this).data('default', $(this).text()); });

        function params(page) {
            var p = { Page: page, PageSize: size };
            $.each(cfg.filters || {}, function (name, sel) {
                var v = $.trim($(sel).val());
                if (v !== '') p[name] = v;
            });
            return p;
        }

        function load(page) {
            state.page = page || 1;
            $body.html('<tr><td colspan="' + cfg.colspan + '" class="text-center text-muted py-5">' +
                '<span class="spinner-border spinner-border-sm text-success me-2"></span>Cargando…</td></tr>');
            return $.getJSON(cfg.urls.listar, params(state.page)).done(function (res) {
                if (res.items.length === 0 && state.page > 1) { load(state.page - 1); return; }
                state.items = {};
                if (res.items.length === 0) { $body.html(C.emptyRow(cfg.colspan)); $info.text(''); $pager.empty(); return; }
                var html = '';
                $.each(res.items, function (_, it) { state.items[it[cfg.idField]] = it; html += cfg.row(it); });
                $body.html(html);
                $info.text(C.infoText(res));
                $pager.html(C.pagerHtml(res.page, res.total, res.pageSize));
            }).fail(function (xhr) {
                $body.html('<tr><td colspan="' + cfg.colspan + '" class="text-center text-danger py-5">No se pudo cargar la información.</td></tr>');
                C.fail(xhr);
            });
        }

        function clearErrors() {
            $form.removeClass('was-validated').find('.is-invalid').removeClass('is-invalid');
            $form.find('[data-error-for]').each(function () { $(this).text($(this).data('default') || ''); });
            $modal.find('.form-alert').addClass('d-none').text('');
        }

        function showAlert(msg) { $modal.find('.form-alert').removeClass('d-none').text(msg); }

        function openForm(id) {
            clearErrors();
            $form[0].reset();
            $modal.find('.modal-title').text(id ? cfg.titleEdit : cfg.titleNew);
            if (!id) { cfg.fill(null, false); modal.show(); return; }
            $.getJSON(cfg.urls.obtener, { id: id }).done(function (it) {
                cfg.fill(it, true);
                modal.show();
            }).fail(C.fail);
        }

        $form.on('submit', function (e) {
            e.preventDefault();
            clearErrors();
            if (cfg.beforeValidate) cfg.beforeValidate();
            if (!this.checkValidity()) { $form.addClass('was-validated'); return; }

            var $btn = $form.find('[type=submit]'), original = $btn.html();
            $btn.prop('disabled', true).html('<span class="spinner-border spinner-border-sm me-1"></span>Guardando…');
            C.postJson(cfg.urls.guardar, cfg.read()).done(function (res) {
                modal.hide();
                C.toast(res.message, 'success');
                load(state.page);
            }).fail(function (xhr) {
                var r = xhr.responseJSON;
                if (xhr.status === 400 && r && r.errors) {
                    $.each(r.errors, function (field, msg) {
                        $form.find('[name="' + field + '"]').addClass('is-invalid');
                        $form.find('[data-error-for="' + field + '"]').text(msg);
                    });
                    showAlert(r.message);
                } else if (r && r.message && xhr.status !== 401) {
                    showAlert(r.message);
                } else { C.fail(xhr); }
            }).always(function () { $btn.prop('disabled', false).html(original); });
        });

        $body.on('click', '[data-action]', function () {
            var id = $(this).data('id'), act = $(this).data('action'), it = state.items[id];
            if (!it) return;
            if (act === 'edit') { openForm(id); return; }
            if (act === 'toggle') {
                C.postJson(cfg.urls.estado, { id: id, activo: !it.activo })
                    .done(function (res) { C.toast(res.message, 'success'); load(state.page); }).fail(C.fail);
                return;
            }
            if (act === 'delete') {
                C.confirm({
                    title: 'Eliminar registro', okText: 'Eliminar', danger: true,
                    message: cfg.deleteMessage ? cfg.deleteMessage(it) : '¿Seguro que deseas eliminar este registro? No se puede deshacer.'
                }).done(function () {
                    C.postJson(cfg.urls.eliminar, { id: id })
                        .done(function (res) { C.toast(res.message, 'success'); load(state.page); }).fail(C.fail);
                });
                return;
            }
            if (cfg.actions && cfg.actions[act]) cfg.actions[act](it, { reload: function () { load(state.page); } });
        });

        $.each(cfg.filters || {}, function (_, sel) {
            $(sel).on('input change', function () {
                clearTimeout(state.timer);
                state.timer = setTimeout(function () { load(1); }, 300);
            });
        });
        $('[data-clear-filters]').on('click', function () {
            $.each(cfg.filters || {}, function (_, sel) { $(sel).val(''); });
            load(1);
        });
        C.bindPager($pager, load);
        if (cfg.btnNew) $(cfg.btnNew).on('click', function () { openForm(null); });

        load(1);
        return { reload: function () { load(state.page); }, open: openForm };
    };
})(jQuery);
