
SET NOCOUNT ON;
USE ChacraDirecta;
DECLARE @Cli INT = (SELECT UsuarioId FROM dbo.Usuario WHERE Email = N'ana@correo.pe');
DECLARE @Adm INT = (SELECT UsuarioId FROM dbo.Usuario WHERE Email = N'admin@chacradirecta.pe');
DECLARE @Zona INT = (SELECT TOP (1) ZonaId FROM dbo.ZonaEntrega WHERE Activo = 1 ORDER BY ZonaId);
DECLARE @Lote INT, @Prod INT;
SELECT TOP (1) @Lote = l.LoteId, @Prod = p.ProductorId FROM dbo.Lote l INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
 WHERE l.Activo = 1 AND p.Activo = 1 AND l.FechaVencimiento >= DATEADD(DAY, 3, CAST(GETDATE() AS DATE)) AND l.StockActual >= 3 ORDER BY l.LoteId;
IF @Cli IS NULL OR @Adm IS NULL OR @Zona IS NULL OR @Lote IS NULL BEGIN PRINT 'Faltan datos de prueba.'; RETURN; END

DECLARE @Compra INT, @Pago INT, @Pago2 INT, @n INT, @x DECIMAL(10,2), @e NVARCHAR(20);
DECLARE @r TABLE (CompraId INT, Codigo NVARCHAR(24), Repetida BIT);
DECLARE @p TABLE (PagoId INT, Importe DECIMAL(10,2));
DECLARE @h1 CHAR(64) = REPLICATE('a', 64), @h2 CHAR(64) = REPLICATE('b', 64);

BEGIN TRAN;
IF NOT EXISTS (SELECT 1 FROM dbo.ProductorZona WHERE ProductorId = @Prod AND ZonaId = @Zona) INSERT dbo.ProductorZona VALUES (@Prod, @Zona);
EXEC dbo.usp_Carrito_Agregar @ClienteId = @Cli, @LoteId = @Lote, @Cantidad = 2;
INSERT @r EXEC dbo.usp_Compra_Confirmar @ClienteId = @Cli, @ZonaId = @Zona, @DireccionEntrega = N'Av. Prueba 123',
     @FechaEntrega = DATEADD(DAY, 2, CAST(GETDATE() AS DATE)), @ClaveIdempotencia = NEWID();
SELECT @Compra = CompraId FROM @r;


INSERT @p EXEC dbo.usp_Pago_Registrar @ClienteId = @Cli, @CompraId = @Compra, @MetodoPago = N'Yape', @NumeroOperacion = N'OP-0001',
     @FechaPago = CAST(GETDATE() AS DATE), @NombreOriginal = N'voucher.pdf', @NombreArchivo = N'00000000000000000000000000000001.pdf',
     @ContentType = N'application/pdf', @Extension = N'.pdf', @TamanoBytes = 1000, @Hash = @h1;
SELECT @Pago = PagoId, @x = Importe FROM @p;
PRINT CASE WHEN @x = dbo.fn_ImporteVigenteCompra(@Compra) AND (SELECT EstadoPago FROM dbo.Compra WHERE CompraId = @Compra) = 'Enviado'
           THEN 'PASS  1. pago registrado con importe del servidor' ELSE 'FAIL  1. pago registrado' END;


PRINT CASE WHEN (SELECT EstadoPago FROM dbo.Compra WHERE CompraId = @Compra) <> 'Aprobado' THEN 'PASS  2. compra aún no figura como pagada' ELSE 'FAIL  2.' END;


EXEC dbo.usp_Pago_CambiarEstado @PagoId = @Pago, @NuevoEstado = N'EnRevision', @AdminId = @Adm;
EXEC dbo.usp_Pago_CambiarEstado @PagoId = @Pago, @NuevoEstado = N'Aprobado', @AdminId = @Adm;
PRINT CASE WHEN (SELECT EstadoPago FROM dbo.Compra WHERE CompraId = @Compra) = 'Aprobado'
            AND (SELECT COUNT(*) FROM dbo.PagoHistorial WHERE PagoId = @Pago) = 3 AND (SELECT RevisadoPor FROM dbo.Pago WHERE PagoId = @Pago) = @Adm
           THEN 'PASS  3. aprobación registrada con usuario e historial' ELSE 'FAIL  3.' END;


UPDATE dbo.Pago SET Estado = 'EnRevision' WHERE PagoId = @Pago;  
EXEC dbo.usp_Pago_CambiarEstado @PagoId = @Pago, @NuevoEstado = N'Rechazado', @Motivo = N'Monto no coincide', @AdminId = @Adm;
SET @n = 0;
INSERT @p EXEC dbo.usp_Pago_Registrar @ClienteId = @Cli, @CompraId = @Compra, @MetodoPago = N'Yape', @NumeroOperacion = N'OP-0001',
     @FechaPago = CAST(GETDATE() AS DATE), @NombreOriginal = N'voucher2.png', @NombreArchivo = N'00000000000000000000000000000002.png',
     @ContentType = N'image/png', @Extension = N'.png', @TamanoBytes = 2000, @Hash = @h2;
SELECT @n = COUNT(*) FROM dbo.Pago WHERE CompraId = @Compra AND Estado <> 'Rechazado';
PRINT CASE WHEN @n = 1 AND (SELECT EstadoPago FROM dbo.Compra WHERE CompraId = @Compra) = 'Enviado'
           THEN 'PASS  4. reenvío tras rechazo permitido' ELSE 'FAIL  4.' END;


BEGIN TRY
    DECLARE @otro INT = (SELECT TOP (1) UsuarioId FROM dbo.Usuario WHERE UsuarioId <> @Cli ORDER BY UsuarioId);
    EXEC dbo.usp_Pago_Registrar @ClienteId = @otro, @CompraId = @Compra, @MetodoPago = N'Plin', @NumeroOperacion = N'OP-9999',
         @FechaPago = CAST(GETDATE() AS DATE), @NombreOriginal = N'x.pdf', @NombreArchivo = N'00000000000000000000000000000003.pdf',
         @ContentType = N'application/pdf', @Extension = N'.pdf', @TamanoBytes = 10, @Hash = @h1;
    PRINT 'FAIL  5. un cliente ajeno pudo pagar';
END TRY
BEGIN CATCH
    PRINT CASE WHEN ERROR_NUMBER() IN (50203, 50205, 50208) THEN 'PASS  5. pago de cliente ajeno bloqueado'
               ELSE CONCAT('FAIL  5. error inesperado ', ERROR_NUMBER(), ': ', ERROR_MESSAGE()) END;
END CATCH
IF @@TRANCOUNT > 0 ROLLBACK;
PRINT 'Fin. Todo se revirtió (ROLLBACK).';
