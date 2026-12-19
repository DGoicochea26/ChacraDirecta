
(function ($) {
    'use strict';
    var C = window.chacra;
    C.cart = {
        setCount: function (n) { $('#cartBadge').text(n).toggleClass('d-none', !n); },
        refresh: function () {
            if (!$('#cartBadge').length) return;
            $.getJSON('/Carrito/Contar').done(function (r) { C.cart.setCount(r.items); });
        },
        add: function (loteId, cantidad) {
            return C.postJson('/Carrito/Agregar', { loteId: loteId, cantidad: cantidad })
                .done(function (res) { C.toast(res.message, 'success'); C.cart.setCount(res.id); })
                .fail(C.fail);
        }
    };
    $(function () {
        C.cart.refresh();
        if ($('#pedBadge').length) {
            $.getJSON('/Pedidos/Resumen').done(function (r) { $('#pedBadge').text(r.pendientes).toggleClass('d-none', !r.pendientes); });
        }
        if ($('#pagoBadge').length) {
            $.getJSON('/RevisionPagos/Resumen').done(function (r) { var n = r.enviados + r.enRevision; $('#pagoBadge').text(n).toggleClass('d-none', !n); });
        }
    });
})(jQuery);
