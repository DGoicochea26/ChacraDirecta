$(function () {
    var esc = chacra.esc;
    chacra.crud({
        urls: { listar: '/MisPedidos/Listar' },
        tbody: '#tbl', info: '#tblInfo', pager: '#tblPager', colspan: 8, idField: 'compraId',
        filters: { Q: '#fQ', Estado: '#fEstado' },
        row: function (c) {
            var importe = c.totalVigente !== c.total
                ? '<div class="fw-semibold">' + chacra.money(c.totalVigente) + '</div><small class="text-muted text-decoration-line-through">' + chacra.money(c.total) + '</small>'
                : '<span class="fw-semibold">' + chacra.money(c.total) + '</span>';
            return '<tr><td class="fw-semibold">' + esc(c.codigo) + '</td><td>' + chacra.dateTime(c.fechaCompra) + '</td>' +
                '<td>' + chacra.date(c.fechaEntrega) + '</td><td>' + esc(c.zona) + '</td><td>' + importe + '</td>' +
                '<td>' + chacra.estadoCompra(c.estado) + '</td>' +
                '<td><small class="text-muted">' + c.pedidosEntregados + ' de ' + c.pedidosTotal + ' entregado(s)</small></td>' +
                '<td class="text-end"><a class="btn btn-sm btn-outline-success" href="/MisPedidos/Detalle/' + c.compraId + '"><i class="bi bi-eye"></i> Ver</a></td></tr>';
        }
    });
});
