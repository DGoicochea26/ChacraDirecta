# Scripts de la Fase 4 (pagos con comprobante)
Ejecutar sobre `ChacraDirecta` con las fases 1 a 3 aplicadas. Incrementales e idempotentes; no borran datos.
1. `01_Fase4_Esquema.sql` — `Compra.EstadoPago`; tablas `Pago`, `PagoComprobante`, `PagoHistorial`; índice único que impide dos pagos vigentes por compra.
2. `02_Fase4_ProcedimientosAlmacenados.sql` — registro, revisión, listados y consulta del comprobante.
3. `03_Pruebas_Manuales.sql` — opcional; PASS/FAIL dentro de una transacción con ROLLBACK.
