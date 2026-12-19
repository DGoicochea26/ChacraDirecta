$(function () {
    var esc = chacra.esc, timers = {};

    function groupByProductor(lineas) {
        var g = {}, order = [];
        $.each(lineas, function (_, l) {
            if (!g[l.productorId]) { g[l.productorId] = { nombre: l.productor, lineas: [] }; order.push(l.productorId); }
            g[l.productorId].lineas.push(l);
        });
        return $.map(order, function (id) { return g[id]; });
    }

    function lineHtml(l) {
        var img = l.imagenUrl ? '<img class="thumb" style="width:56px;height:56px" src="' + esc(l.imagenUrl) + '" alt="" />' : '<span class="thumb" style="width:56px;height:56px"><i class="bi bi-basket"></i></span>';
        var step = l.vendeEnteros ? '1' : '0.5', min = l.vendeEnteros ? '1' : '0.5';
        return '<div class="cart-line ' + (l.problema ? 'has-problem' : '') + '" data-lote="' + l.loteId + '">' + img +
            '<div><div class="fw-semibold">' + esc(l.producto) + '</div>' +
            '<small class="text-muted">' + chacra.money(l.precioUnitario) + ' / ' + esc(l.unidadMedida) + ' · vence ' + chacra.date(l.fechaVencimiento) + '</small>' +
            (l.problema ? '<div class="text-danger small mt-1"><i class="bi bi-exclamation-circle"></i> ' + esc(l.problema) + '</div>' : '') + '</div>' +
            '<input type="number" class="form-control form-control-sm qty" value="' + l.cantidad + '" min="' + min + '" step="' + step + '" max="' + l.stockActual + '" aria-label="Cantidad" />' +
            '<div class="line-total">' + chacra.money(l.importe) + '</div>' +
            '<button type="button" class="btn btn-sm btn-icon btn-outline-danger btn-remove" title="Eliminar"><i class="bi bi-trash"></i></button></div>';
    }

    function render(c) {
        if (!c.lineas.length) {
            $('#cartRoot').html('<div class="card-soft"><div class="empty-state"><i class="bi bi-cart"></i><div class="fw-semibold">Tu carrito está vacío</div>' +
                '<small>Explora el catálogo y agrega productos frescos.</small><div class="mt-3"><a class="btn btn-chacra" href="/Catalogo">Ir al catálogo</a></div></div></div>');
            chacra.cart.setCount(0);
            return;
        }
        var left = '';
        $.each(groupByProductor(c.lineas), function (_, g) {
            left += '<div class="cart-group"><div class="cart-group-head"><i class="bi bi-person-workspace text-chacra"></i> ' + esc(g.nombre) + '</div>';
            $.each(g.lineas, function (_, l) { left += lineHtml(l); });
            left += '</div>';
        });
        var aviso = c.tieneProblemas
            ? '<div class="alert alert-danger py-2 small mb-3"><i class="bi bi-exclamation-triangle"></i> Algunos productos ya no están disponibles o no hay stock suficiente. Corrige las cantidades o elimínalos para continuar.</div>' : '';
        var right = '<aside class="summary-card"><h5 class="mb-3">Resumen de compra</h5>' + aviso +
            '<div class="summary-row"><span>Productos (' + c.totalItems + ')</span><span>' + chacra.money(c.subtotal) + '</span></div>' +
            '<div class="summary-row text-muted small"><span>Envío</span><span>Se calcula según la zona</span></div>' +
            '<div class="summary-row summary-total"><span>Subtotal</span><span>' + chacra.money(c.subtotal) + '</span></div>' +
            (c.puedeConfirmar
                ? '<a class="btn btn-chacra w-100 mt-3" href="/Carrito/Checkout">Continuar con la compra</a>'
                : '<button class="btn btn-chacra w-100 mt-3" disabled>Continuar con la compra</button>') +
            '<button type="button" class="btn btn-outline-secondary w-100 mt-2" id="btnVaciar"><i class="bi bi-trash"></i> Vaciar carrito</button></aside>';
        $('#cartRoot').html('<div class="cart-layout"><div>' + left + '</div>' + right + '</div>');
        chacra.cart.setCount(c.totalItems);
    }

    function load() {
        return $.getJSON('/Carrito/Obtener').done(render).fail(function (xhr) { $('#cartRoot').empty(); chacra.fail(xhr); });
    }

    $('#cartRoot').on('input', '.qty', function () {
        var $i = $(this), lote = $i.closest('.cart-line').data('lote');
        clearTimeout(timers[lote]);
        timers[lote] = setTimeout(function () {
            if (!$i[0].checkValidity() || !$i.val()) {
                chacra.toast('Cantidad no válida (mínimo ' + $i.attr('min') + ', máximo ' + $i.attr('max') + ').', 'danger');
                load(); return;
            }
            chacra.postJson('/Carrito/ActualizarCantidad', { loteId: lote, cantidad: parseFloat($i.val()) })
                .done(function () { load(); })
                .fail(function (xhr) { chacra.fail(xhr); load(); });
        }, 500);
    });

    $('#cartRoot').on('click', '.btn-remove', function () {
        var lote = $(this).closest('.cart-line').data('lote');
        chacra.postJson('/Carrito/Quitar', { id: lote }).done(function (res) { chacra.toast(res.message, 'success'); load(); }).fail(function (xhr) { chacra.fail(xhr); load(); });
    });

    $('#cartRoot').on('click', '#btnVaciar', function () {
        chacra.confirm({ title: 'Vaciar carrito', message: '¿Quitar todos los productos de tu carrito?', okText: 'Vaciar', danger: true }).done(function () {
            chacra.postJson('/Carrito/Vaciar', {}).done(function (res) { chacra.toast(res.message, 'success'); load(); }).fail(chacra.fail);
        });
    });

    load();
});
