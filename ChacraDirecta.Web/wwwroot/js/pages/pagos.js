$(function () {
    var esc = chacra.esc;
    chacra.crud({
        urls: { listar: '/Pagos/Listar' },
        tbody: '#tbl', info: '#tblInfo', pager: '#tblPager', colspan: 5, idField: 'compraId',
        filters: { Q: '#fQ', EstadoPago: '#fEstado' },
        row: function (c) {
            var cancelada = c.estadoCompra === 'Cancelada';
            var estado = cancelada ? '<span class="badge badge-bad">Pedido cancelado</span>' : chacra.estadoPago(c.estadoPago);
            var nota = c.estadoPago === 'Rechazado' && c.motivoRechazo ? '<div class="small text-danger">Motivo: ' + esc(c.motivoRechazo) + '</div>' : '';
            var accion = cancelada ? '' :
                (c.estadoPago === 'Pendiente' || c.estadoPago === 'Rechazado'
                    ? '<a class="btn btn-sm btn-chacra" href="/Pagos/Compra/' + c.compraId + '"><i class="bi bi-credit-card"></i> ' + (c.estadoPago === 'Rechazado' ? 'Reenviar' : 'Pagar') + '</a>'
                    : '<a class="btn btn-sm btn-outline-success" href="/Pagos/Compra/' + c.compraId + '"><i class="bi bi-eye"></i> Ver</a>');
            return '<tr><td class="fw-semibold">' + esc(c.codigo) + '</td><td>' + chacra.dateTime(c.fechaCompra) + '</td>' +
                '<td class="fw-semibold">' + (cancelada ? '—' : chacra.money(c.importe)) + '</td><td>' + estado + nota + '</td>' +
                '<td class="text-end">' + accion + '</td></tr>';
        }
    });
});
