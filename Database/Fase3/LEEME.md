# Scripts de la Fase 3 (carrito, pedidos y marketplace)

Ejecutar sobre la base `ChacraDirecta` que ya tiene aplicadas las fases 1 y 2.
SQL Server 2017 o superior. Ambos scripts son incrementales e idempotentes (se pueden re-ejecutar) y **no borran datos ni tablas**.

| Orden | Script | Qué hace |
|---|---|---|
| 1 | `01_Fase3_Esquema.sql` | Agrega columnas a `Compra` (Codigo, ClaveIdempotencia) y `Pedido` (Codigo, Motivo, FechaActualizacion); crea `Carrito`, `CarritoDetalle` y `PedidoEstadoHistorial`; índices; recrea la restricción `CK_Pedido_Estado` para admitir los estados `Aceptado` y `Rechazado` |
| 2 | `02_Fase3_ProcedimientosAlmacenados.sql` | Procedimientos del carrito, de la confirmación transaccional de la compra, de los pedidos (productor y administrador) y de Mis pedidos; reemplaza `usp_Catalogo_Listar` (agrega filtro por zona, orden y lote sugerido) |

Las tablas `Compra`, `Pedido` y `PedidoDetalle` ya existían desde la fase 1 y se reutilizan:
`Compra` = pedido principal del cliente; `Pedido` = parte que atiende cada productor; `PedidoDetalle` = líneas con el precio copiado al momento de la compra.
