# Chacra Directa — Fase 4 de 5 (pagos con comprobante y validación administrativa)

ASP.NET Core MVC (.NET 8), C#, SQL Server, Dapper, Bootstrap 5, jQuery, AJAX + JSON.

## Qué se agregó
| Módulo | Rol | Qué hace |
|---|---|---|
| Mis pagos | Cliente | Lista sus pedidos con importe pendiente y estado de pago; filtros y paginación |
| Pago del pedido | Cliente | Código del pedido, importe (calculado por el servidor, no editable), formulario con método, n.º de operación, fecha y comprobante PDF/JPG/PNG (máx. 5 MB) con vista previa; historial de envíos, motivo de rechazo y reenvío tras un rechazo |
| Revisión de pagos | Administrador | Bandeja con filtros (estado, fechas, cliente/pedido/operación), vista del comprobante (imagen o PDF), abrir/descargar, iniciar revisión, aprobar, rechazar con motivo, historial con fecha y usuario |
| Comprobantes | Cliente dueño / Administrador | Entrega del archivo con control de dueño; el productor no tiene acceso |

**Estados:** Pendiente de pago → Comprobante enviado → En revisión → Pago aprobado | Pago rechazado (tras rechazo el cliente envía otro).
**Seguridad:** solo el administrador cambia estados (se valida en el servicio y otra vez en el procedimiento almacenado por rol); el cliente se toma siempre de la sesión; el importe nunca viene del formulario; un solo pago vigente por compra (índice único filtrado) y rechazo de n.º de operación o archivo (hash SHA-256) ya usados; al aprobar se verifica que el importe siga vigente; el pedido solo figura como pagado tras la aprobación.
**Archivos:** se validan extensión, tamaño y firma real del contenido (un `.exe` renombrado a `.pdf` se rechaza); se guardan fuera de `wwwroot` con nombre generado (guid), en `ChacraDirecta.Web/App_Data/comprobantes` (configurable con `Pagos:CarpetaComprobantes`); en la base solo se guarda la referencia. Haz respaldo de esa carpeta junto con la base de datos.

## Instalación (sobre la fase 3)
1. En SQL Server, sobre `ChacraDirecta`, ejecuta en orden (detalle en `Database/Fase4/LEEME.md`):
   `Database/Fase4/01_Fase4_Esquema.sql` y `02_Fase4_ProcedimientosAlmacenados.sql`. Incrementales e idempotentes; no borran datos.
2. Desde la carpeta raíz (la que contiene `ChacraDirecta.sln`): `dotnet restore`, `dotnet build`, `dotnet test`.
3. `cd ChacraDirecta.Web` y `dotnet run --launch-profile ChacraDirecta.Web`.
4. Opcional, en `appsettings.json`:
   `"Pagos": { "Instrucciones": "Yape/Plin: 999 999 999 · BCP cta. … a nombre de …" }` muestra los datos de cuenta al cliente.

## Recorrido de prueba
1. Cliente (ana@correo.pe) con un pedido hecho en la fase 3 → *Mis pagos* → *Pagar* → adjunta un PDF/JPG/PNG → queda "Comprobante enviado".
2. Administrador → *Revisión de pagos* → abre el pago → *Iniciar revisión* → *Aprobar* (o *Rechazar* con motivo).
3. Cliente: ve el estado; si fue rechazado, *Reenviar*.
4. Prueba SQL opcional: `Database/Fase4/03_Pruebas_Manuales.sql` (termina en ROLLBACK; lee PASS/FAIL en *Messages*).

## Lista de comprobación
- [ ] Scripts de la fase 4 sin errores; `dotnet build` sin errores; `dotnet test` verde
- [ ] Subir `.exe`, `.docx` o un `.pdf` falso → rechazado; archivo > 5 MB → rechazado
- [ ] Segundo envío con el mismo n.º de operación o el mismo archivo → rechazado
- [ ] Productor: no ve el menú de pagos; `/RevisionPagos` y `/Comprobantes/Ver/{id}` → acceso denegado
- [ ] Cliente no puede abrir el comprobante ni la página de pago de otra persona
- [ ] El pedido aparece como pagado solo tras *Aprobar*
- [ ] Vista previa y responsive correctos en celular

## Pendiente
Reembolsos cuando una parte del pedido se rechaza después de pagar (hoy se exige rechazar el comprobante y enviar uno nuevo), mostrar el estado de pago al productor, notificaciones por correo. Fase 5: documentación RUP, ECU, diagramas, SEPTE e informe.
