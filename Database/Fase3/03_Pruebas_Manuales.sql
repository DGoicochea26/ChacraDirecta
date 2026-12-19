
SET NOCOUNT ON;
USE ChacraDirecta;

DECLARE @Cliente INT = (SELECT UsuarioId FROM dbo.Usuario WHERE Email = N'ana@correo.pe');
DECLARE @Zona INT = (SELECT TOP (1) ZonaId FROM dbo.ZonaEntrega WHERE Activo = 1 ORDER BY ZonaId);
DECLARE @Lote INT, @Prod INT, @Stock0 DECIMAL(10,2), @Precio DECIMAL(10,2);

SELECT TOP (1) @Lote = l.LoteId, @Prod = p.ProductorId, @Stock0 = l.StockActual, @Precio = l.PrecioUnitario
FROM dbo.Lote l
INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
INNER JOIN dbo.Categoria c ON c.CategoriaId = p.CategoriaId
WHERE l.Activo = 1 AND p.Activo = 1 AND pr.Activo = 1 AND c.Activo = 1
  AND l.FechaVencimiento >= DATEADD(DAY, 3, CAST(GETDATE() AS DATE)) AND l.StockActual >= 3
ORDER BY l.LoteId;

IF @Cliente IS NULL OR @Zona IS NULL OR @Lote IS NULL
BEGIN
    PRINT 'No se puede ejecutar: faltan el cliente de prueba, una zona activa o un lote vigente con stock >= 3.';
    RETURN;
END

DECLARE @Usuario INT = (SELECT UsuarioId FROM dbo.Productor WHERE ProductorId = @Prod);
DECLARE @Clave UNIQUEIDENTIFIER = NEWID(), @Entrega DATE = DATEADD(DAY, 2, CAST(GETDATE() AS DATE));
DECLARE @r1 TABLE (CompraId INT, Codigo NVARCHAR(24), Repetida BIT);
DECLARE @r2 TABLE (CompraId INT, Codigo NVARCHAR(24), Repetida BIT);
DECLARE @CompraId INT, @PedidoId INT, @Aux DECIMAL(10,2), @AuxInt INT;

BEGIN TRAN;


IF NOT EXISTS (SELECT 1 FROM dbo.ProductorZona WHERE ProductorId = @Prod AND ZonaId = @Zona)
    INSERT dbo.ProductorZona (ProductorId, ZonaId) VALUES (@Prod, @Zona);
DELETE d FROM dbo.CarritoDetalle d INNER JOIN dbo.Carrito ca ON ca.CarritoId = d.CarritoId WHERE ca.ClienteId = @Cliente;


EXEC dbo.usp_Carrito_Agregar @ClienteId = @Cliente, @LoteId = @Lote, @Cantidad = 2;
SELECT @Aux = Cantidad FROM dbo.CarritoDetalle d INNER JOIN dbo.Carrito ca ON ca.CarritoId = d.CarritoId
 WHERE ca.ClienteId = @Cliente AND d.LoteId = @Lote;
PRINT CASE WHEN @Aux = 2 THEN 'PASS  1. agregar al carrito' ELSE 'FAIL  1. agregar al carrito' END;


EXEC dbo.usp_Carrito_ActualizarCantidad @ClienteId = @Cliente, @LoteId = @Lote, @Cantidad = 3;
SELECT @Aux = Cantidad FROM dbo.CarritoDetalle d INNER JOIN dbo.Carrito ca ON ca.CarritoId = d.CarritoId
 WHERE ca.ClienteId = @Cliente AND d.LoteId = @Lote;
PRINT CASE WHEN @Aux = 3 THEN 'PASS  2. modificar cantidad' ELSE 'FAIL  2. modificar cantidad' END;


EXEC dbo.usp_Carrito_Quitar @ClienteId = @Cliente, @LoteId = @Lote;
SELECT @AuxInt = COUNT(*) FROM dbo.CarritoDetalle d INNER JOIN dbo.Carrito ca ON ca.CarritoId = d.CarritoId WHERE ca.ClienteId = @Cliente;
PRINT CASE WHEN @AuxInt = 0 THEN 'PASS  3. eliminar del carrito' ELSE 'FAIL  3. eliminar del carrito' END;
EXEC dbo.usp_Carrito_Agregar @ClienteId = @Cliente, @LoteId = @Lote, @Cantidad = 2;


INSERT @r1 EXEC dbo.usp_Compra_Confirmar @ClienteId = @Cliente, @ZonaId = @Zona,
     @DireccionEntrega = N'Av. de Prueba 123', @FechaEntrega = @Entrega, @ClaveIdempotencia = @Clave;
SELECT @CompraId = CompraId FROM @r1;
SELECT @PedidoId = PedidoId FROM dbo.Pedido WHERE CompraId = @CompraId AND ProductorId = @Prod;
PRINT CASE WHEN @CompraId IS NOT NULL AND @PedidoId IS NOT NULL THEN 'PASS  4a. compra y pedido por productor creados' ELSE 'FAIL  4a. compra y pedido por productor creados' END;
SELECT @Aux = StockActual FROM dbo.Lote WHERE LoteId = @Lote;
PRINT CASE WHEN @Aux = @Stock0 - 2 THEN 'PASS  4b. stock descontado' ELSE 'FAIL  4b. stock descontado' END;
SELECT @Aux = PrecioUnitario FROM dbo.PedidoDetalle WHERE PedidoId = @PedidoId AND LoteId = @Lote;
PRINT CASE WHEN @Aux = @Precio THEN 'PASS  4c. precio copiado al detalle' ELSE 'FAIL  4c. precio copiado al detalle' END;
SELECT @AuxInt = COUNT(*) FROM dbo.CarritoDetalle d INNER JOIN dbo.Carrito ca ON ca.CarritoId = d.CarritoId WHERE ca.ClienteId = @Cliente;
PRINT CASE WHEN @AuxInt = 0 THEN 'PASS  4d. carrito vaciado' ELSE 'FAIL  4d. carrito vaciado' END;
SELECT @AuxInt = COUNT(*) FROM dbo.LoteMovimiento WHERE LoteId = @Lote AND Tipo = 'Venta' AND Motivo LIKE N'%' + (SELECT Codigo FROM @r1) + N'%';
PRINT CASE WHEN @AuxInt = 1 THEN 'PASS  4e. movimiento de venta registrado' ELSE 'FAIL  4e. movimiento de venta registrado' END;


UPDATE dbo.Lote SET PrecioUnitario = @Precio + 1 WHERE LoteId = @Lote;
SELECT @Aux = PrecioUnitario FROM dbo.PedidoDetalle WHERE PedidoId = @PedidoId AND LoteId = @Lote;
PRINT CASE WHEN @Aux = @Precio THEN 'PASS  5. precio histórico intacto' ELSE 'FAIL  5. precio histórico intacto' END;


INSERT @r2 EXEC dbo.usp_Compra_Confirmar @ClienteId = @Cliente, @ZonaId = @Zona,
     @DireccionEntrega = N'Av. de Prueba 123', @FechaEntrega = @Entrega, @ClaveIdempotencia = @Clave;
SELECT @AuxInt = COUNT(*) FROM dbo.Compra WHERE ClaveIdempotencia = @Clave;
SELECT @Aux = StockActual FROM dbo.Lote WHERE LoteId = @Lote;
PRINT CASE WHEN @AuxInt = 1 AND @Aux = @Stock0 - 2 AND (SELECT Repetida FROM @r2) = 1 AND (SELECT CompraId FROM @r2) = @CompraId
           THEN 'PASS  6. reenvío idempotente' ELSE 'FAIL  6. reenvío idempotente' END;


EXEC dbo.usp_Pedido_CambiarEstado @PedidoId = @PedidoId, @NuevoEstado = N'Rechazado', @Motivo = N'Prueba de rechazo',
     @UsuarioId = @Usuario, @ProductorId = @Prod;
SELECT @Aux = StockActual FROM dbo.Lote WHERE LoteId = @Lote;
PRINT CASE WHEN @Aux = @Stock0 THEN 'PASS  7a. stock devuelto al rechazar' ELSE 'FAIL  7a. stock devuelto al rechazar' END;
PRINT CASE WHEN (SELECT Estado FROM dbo.Compra WHERE CompraId = @CompraId) = 'Cancelada'
           THEN 'PASS  7b. compra marcada como cancelada' ELSE 'FAIL  7b. compra marcada como cancelada' END;
SELECT @AuxInt = COUNT(*) FROM dbo.PedidoEstadoHistorial WHERE PedidoId = @PedidoId;
PRINT CASE WHEN @AuxInt = 2 THEN 'PASS  7c. historial de estados' ELSE 'FAIL  7c. historial de estados' END;


BEGIN TRY
    EXEC dbo.usp_Pedido_CambiarEstado @PedidoId = @PedidoId, @NuevoEstado = N'Aceptado', @Motivo = NULL,
         @UsuarioId = @Usuario, @ProductorId = @Prod;
    PRINT 'FAIL  8. se permitió Rechazado -> Aceptado';
END TRY
BEGIN CATCH
    PRINT CASE WHEN ERROR_NUMBER() = 50123 THEN 'PASS  8. transición Rechazado -> Aceptado bloqueada'
               ELSE CONCAT('FAIL  8. error inesperado ', ERROR_NUMBER(), ': ', ERROR_MESSAGE()) END;
END CATCH

IF @@TRANCOUNT > 0 ROLLBACK;
PRINT 'Fin de la prueba. Todo se revirtió (ROLLBACK): la base de datos no cambió.';
