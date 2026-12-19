$(function () {
    var esc = chacra.esc, esCliente = !!(window.PAGE && window.PAGE.esCliente);
    var state = { page: 1, cat: '', timer: null }, size = 12;

    function card(p) {
        var img = p.imagenUrl
            ? '<img src="' + esc(p.imagenUrl) + '" alt="' + esc(p.nombre) + '" loading="lazy" onerror="this.outerHTML=\'<i class=&quot;bi bi-basket&quot;></i>\'" />'
            : '<i class="bi bi-basket"></i>';
        return '<div class="product-card"><a class="pc-img" href="/Catalogo/Producto/' + p.productoId + '">' + img + '</a><div class="pc-body">' +
            '<div><span class="badge badge-ok">' + esc(p.categoria) + '</span></div>' +
            '<a class="fw-semibold text-decoration-none text-reset" href="/Catalogo/Producto/' + p.productoId + '">' + esc(p.nombre) + '</a>' +
            '<div class="pc-desc">' + esc(p.descripcion || '') + '</div>' +
            '<div class="pc-meta"><i class="bi bi-person-workspace"></i> ' + esc(p.productor) + ' · <i class="bi bi-geo-alt"></i> ' + esc(p.ubicacion) + '</div>' +
            '<div class="pc-price">' + chacra.money(p.precioDesde) + ' <small class="text-muted fw-normal">/ ' + esc(p.unidadMedida) + '</small></div>' +
            '<div class="pc-meta">Disponible: ' + chacra.num(p.stockDisponible) + ' ' + esc(p.unidadMedida) + ' · vence ' + chacra.date(p.proximoVencimiento) + '</div>' +
            '<div class="pc-actions mt-auto"><a class="btn btn-outline-success btn-sm" href="/Catalogo/Producto/' + p.productoId + '">Ver detalle</a>' +
            (esCliente ? '<button type="button" class="btn btn-chacra btn-sm" data-add="' + p.loteIdSugerido + '"><i class="bi bi-cart-plus"></i> Agregar</button>' : '') +
            '</div></div></div>';
    }

    function load(page) {
        state.page = page || 1;
        var q = $.trim($('#fQ').val()), params = { Page: state.page, PageSize: size };
        if (q) params.Q = q;
        if (state.cat) params.CategoriaId = state.cat;
        if ($('#fZona').val()) params.ZonaId = $('#fZona').val();
        if ($('#fOrden').val()) params.Orden = $('#fOrden').val();
        $('#grid').html('<div class="text-center text-muted py-5" style="grid-column:1/-1"><span class="spinner-border spinner-border-sm text-success me-2"></span>Cargando productos…</div>');
        $.getJSON('/Catalogo/Listar', params).done(function (res) {
            if (res.items.length === 0 && state.page > 1) { load(state.page - 1); return; }
            if (res.items.length === 0) {
                $('#grid').html('<div class="empty-state" style="grid-column:1/-1"><i class="bi bi-search"></i><div class="fw-semibold">No hay productos disponibles</div><small>Prueba con otra búsqueda, categoría o zona.</small></div>');
                $('#tblInfo').text(''); $('#tblPager').empty(); return;
            }
            var h = ''; $.each(res.items, function (_, p) { h += card(p); });
            $('#grid').html(h);
            $('#tblInfo').text(chacra.infoText(res));
            $('#tblPager').html(chacra.pagerHtml(res.page, res.total, res.pageSize));
        }).fail(function (xhr) { $('#grid').empty(); chacra.fail(xhr); });
    }

    $.getJSON('/Catalogo/Filtros').done(function (f) {
        var h = '<button type="button" class="chip active" data-cat="">Todas</button>';
        $.each(f.categorias, function (_, c) { h += '<button type="button" class="chip" data-cat="' + c.id + '">' + esc(c.nombre) + '</button>'; });
        $('#chips').html(h);
        var z = '<option value="">Todas las zonas</option>';
        $.each(f.zonas, function (_, i) { z += '<option value="' + i.id + '">' + esc(i.nombre) + '</option>'; });
        $('#fZona').html(z);
    });
    $('#chips').on('click', '.chip', function () {
        $('#chips .chip').removeClass('active'); $(this).addClass('active');
        state.cat = $(this).data('cat') || ''; load(1);
    });
    $('#fQ').on('input', function () { clearTimeout(state.timer); state.timer = setTimeout(function () { load(1); }, 300); });
    $('#fZona, #fOrden').on('change', function () { load(1); });
    chacra.bindPager($('#tblPager'), load);

    $('#grid').on('click', 'button[data-add]', function () {
        var $b = $(this).prop('disabled', true);
        chacra.cart.add(parseInt($b.data('add'), 10), 1).always(function () { $b.prop('disabled', false); });
    });

    load(1);
});
