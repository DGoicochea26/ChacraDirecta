
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO
USE ChacraDirecta;
GO


CREATE OR ALTER FUNCTION dbo.fn_ImporteVigenteCompra (@CompraId INT)
RETURNS DECIMAL(10,2)
AS
BEGIN
    DECLARE @Sub DECIMAL(10,2), @Envio DECIMAL(8,2);
    SELECT @Sub = SUM(p.Subtotal) FROM dbo.Pedido p WHERE p.CompraId = @CompraId AND p.Estado NOT IN ('Rechazado', 'Cancelado');
    SELECT @Envio = CostoEnvio FROM dbo.Compra WHERE CompraId = @CompraId;
    RETURN CASE WHEN @Sub IS NULL THEN NULL ELSE @Sub + @Envio END;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Pago_Registrar
    @ClienteId INT, @CompraId INT, @MetodoPago NVARCHAR(20), @NumeroOperacion NVARCHAR(40), @FechaPago DATE,
    @NombreOriginal NVARCHAR(200), @NombreArchivo NVARCHAR(80), @ContentType NVARCHAR(50),
    @Extension NVARCHAR(5), @TamanoBytes INT, @Hash CHAR(64)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Msg NVARCHAR(400), @EstadoPago NVARCHAR(12), @EstadoCompra NVARCHAR(20), @FechaCompra DATE,
            @Importe DECIMAL(10,2), @PagoId INT, @Hoy DATE = CAST(GETDATE() AS DATE);

    IF @MetodoPago NOT IN (N'Transferencia', N'Yape', N'Plin', N'Deposito') THROW 50200, N'Método de pago no válido.', 1;
    SET @NumeroOperacion = LTRIM(RTRIM(@NumeroOperacion));
    IF LEN(@NumeroOperacion) < 4 THROW 50201, N'Ingresa el número de operación (mínimo 4 caracteres).', 1;
    IF @FechaPago > @Hoy THROW 50202, N'La fecha de pago no puede ser futura.', 1;

    BEGIN TRAN;
        SELECT @EstadoPago = c.EstadoPago, @EstadoCompra = c.Estado, @FechaCompra = CAST(c.FechaCompra AS DATE)
        FROM dbo.Compra c WITH (UPDLOCK, ROWLOCK)
        WHERE c.CompraId = @CompraId AND c.ClienteId = @ClienteId;

        IF @EstadoPago IS NULL THROW 50203, N'El pedido no existe o no te pertenece.', 1;
        IF @EstadoCompra = N'Cancelada' THROW 50204, N'El pedido está cancelado: no requiere pago.', 1;
        IF @EstadoPago NOT IN (N'Pendiente', N'Rechazado')
        BEGIN
            SET @Msg = CASE WHEN @EstadoPago = N'Aprobado' THEN N'Este pedido ya tiene el pago aprobado.'
                            ELSE N'Ya enviaste un comprobante para este pedido y está pendiente de revisión.' END;
            THROW 50205, @Msg, 1;
        END
        IF @FechaPago < DATEADD(DAY, -1, @FechaCompra) THROW 50206, N'La fecha de pago no puede ser anterior a la compra.', 1;

        
        SET @Importe = dbo.fn_ImporteVigenteCompra(@CompraId);
        IF @Importe IS NULL OR @Importe <= 0 THROW 50204, N'El pedido no tiene importe pendiente de pago.', 1;

        IF EXISTS (SELECT 1 FROM dbo.Pago WHERE MetodoPago = @MetodoPago AND NumeroOperacion = @NumeroOperacion AND Estado <> 'Rechazado')
            THROW 50207, N'Ese número de operación ya fue registrado en otro pago.', 1;
        IF EXISTS (SELECT 1 FROM dbo.PagoComprobante pc INNER JOIN dbo.Pago p ON p.PagoId = pc.PagoId
                   WHERE pc.HashSha256 = @Hash AND p.Estado <> 'Rechazado')
            THROW 50208, N'Este comprobante ya fue utilizado en otro pago.', 1;

        INSERT dbo.Pago (CompraId, Importe, MetodoPago, NumeroOperacion, FechaPago, Estado)
        VALUES (@CompraId, @Importe, @MetodoPago, @NumeroOperacion, @FechaPago, 'Enviado');
        SET @PagoId = CAST(SCOPE_IDENTITY() AS INT);

        INSERT dbo.PagoComprobante (PagoId, NombreOriginal, NombreArchivo, ContentType, Extension, TamanoBytes, HashSha256)
        VALUES (@PagoId, @NombreOriginal, @NombreArchivo, @ContentType, @Extension, @TamanoBytes, @Hash);

        INSERT dbo.PagoHistorial (PagoId, EstadoAnterior, EstadoNuevo, Motivo, UsuarioId)
        VALUES (@PagoId, NULL, 'Enviado', N'Comprobante enviado', @ClienteId);

        UPDATE dbo.Compra SET EstadoPago = 'Enviado' WHERE CompraId = @CompraId;
    COMMIT;

    SELECT @PagoId AS PagoId, @Importe AS Importe;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Pago_CambiarEstado
    @PagoId INT, @NuevoEstado NVARCHAR(12), @Motivo NVARCHAR(200) = NULL, @AdminId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Actual NVARCHAR(12), @CompraId INT, @Importe DECIMAL(10,2), @Vigente DECIMAL(10,2), @Msg NVARCHAR(400);
    SET @Motivo = NULLIF(LTRIM(RTRIM(@Motivo)), N'');

    
    IF NOT EXISTS (SELECT 1 FROM dbo.Usuario u INNER JOIN dbo.Rol r ON r.RolId = u.RolId
                   WHERE u.UsuarioId = @AdminId AND u.Activo = 1 AND r.Nombre = N'Administrador')
        THROW 50210, N'Solo el administrador puede revisar pagos.', 1;
    IF @NuevoEstado NOT IN (N'EnRevision', N'Aprobado', N'Rechazado') THROW 50211, N'El estado solicitado no es válido.', 1;
    IF @NuevoEstado = N'Rechazado' AND @Motivo IS NULL THROW 50212, N'Indica el motivo del rechazo.', 1;

    BEGIN TRAN;
        SELECT @Actual = Estado, @CompraId = CompraId, @Importe = Importe
        FROM dbo.Pago WITH (UPDLOCK, ROWLOCK) WHERE PagoId = @PagoId;
        IF @Actual IS NULL THROW 50213, N'El pago no existe.', 1;

        IF NOT ((@Actual = N'Enviado' AND @NuevoEstado = N'EnRevision')
             OR (@Actual = N'EnRevision' AND @NuevoEstado IN (N'Aprobado', N'Rechazado')))
        BEGIN
            SET @Msg = CONCAT(N'No se puede cambiar un pago de "', @Actual, N'" a "', @NuevoEstado, N'".');
            THROW 50214, @Msg, 1;
        END

        IF @NuevoEstado = N'Aprobado'
        BEGIN
            SET @Vigente = dbo.fn_ImporteVigenteCompra(@CompraId);
            IF @Vigente IS NULL OR @Vigente <> @Importe
                THROW 50215, N'El importe del pedido cambió después del pago. Rechaza el comprobante para que el cliente envíe uno nuevo.', 1;
        END

        UPDATE dbo.Pago
           SET Estado = @NuevoEstado,
               MotivoRechazo = CASE WHEN @NuevoEstado = N'Rechazado' THEN @Motivo ELSE NULL END,
               RevisadoPor = @AdminId, FechaRevision = SYSDATETIME(), FechaActualizacion = SYSDATETIME()
         WHERE PagoId = @PagoId;

        INSERT dbo.PagoHistorial (PagoId, EstadoAnterior, EstadoNuevo, Motivo, UsuarioId)
        VALUES (@PagoId, @Actual, @NuevoEstado, @Motivo, @AdminId);

        UPDATE dbo.Compra SET EstadoPago = @NuevoEstado WHERE CompraId = @CompraId;
    COMMIT;
    SELECT @NuevoEstado AS Estado;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Pago_Revision_Listar
    @Buscar NVARCHAR(100) = NULL, @Estado NVARCHAR(12) = NULL, @Desde DATE = NULL, @Hasta DATE = NULL,
    @Pagina INT = 1, @TamPagina INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    IF @Pagina < 1 SET @Pagina = 1;
    IF @TamPagina < 1 SET @TamPagina = 10;
    IF @TamPagina > 100 SET @TamPagina = 100;
    SELECT p.PagoId, c.Codigo AS CompraCodigo, u.Nombres + N' ' + u.Apellidos AS Cliente, p.Importe, p.MetodoPago,
           p.NumeroOperacion, p.FechaPago, p.FechaRegistro, p.Estado, COUNT(*) OVER() AS TotalRows
    FROM dbo.Pago p
    INNER JOIN dbo.Compra c ON c.CompraId = p.CompraId
    INNER JOIN dbo.Usuario u ON u.UsuarioId = c.ClienteId
    WHERE (@Buscar IS NULL OR c.Codigo LIKE N'%' + @Buscar + N'%' OR p.NumeroOperacion LIKE N'%' + @Buscar + N'%'
           OR u.Nombres LIKE N'%' + @Buscar + N'%' OR u.Apellidos LIKE N'%' + @Buscar + N'%')
      AND (@Estado IS NULL OR p.Estado = @Estado)
      AND (@Desde IS NULL OR CAST(p.FechaRegistro AS DATE) >= @Desde)
      AND (@Hasta IS NULL OR CAST(p.FechaRegistro AS DATE) <= @Hasta)
    ORDER BY CASE WHEN p.Estado IN ('Enviado', 'EnRevision') THEN 0 ELSE 1 END, p.FechaRegistro DESC, p.PagoId DESC
    OFFSET (@Pagina - 1) * @TamPagina ROWS FETCH NEXT @TamPagina ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Pago_Resumen
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(ISNULL(SUM(CASE WHEN Estado = 'Enviado' THEN 1 ELSE 0 END), 0) AS INT) AS Enviados,
           CAST(ISNULL(SUM(CASE WHEN Estado = 'EnRevision' THEN 1 ELSE 0 END), 0) AS INT) AS EnRevision,
           CAST(ISNULL(SUM(CASE WHEN Estado = 'Aprobado' THEN 1 ELSE 0 END), 0) AS INT) AS Aprobados,
           CAST(ISNULL(SUM(CASE WHEN Estado = 'Rechazado' THEN 1 ELSE 0 END), 0) AS INT) AS Rechazados,
           ISNULL(SUM(CASE WHEN Estado = 'Aprobado' THEN Importe ELSE 0 END), 0) AS ImporteAprobado
    FROM dbo.Pago;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Pago_Detalle @PagoId INT
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT p.PagoId, p.CompraId, c.Codigo AS CompraCodigo, u.Nombres + N' ' + u.Apellidos AS Cliente, u.Email AS ClienteEmail,
           p.Importe, p.MetodoPago, p.NumeroOperacion, p.FechaPago, p.Estado, p.MotivoRechazo, p.FechaRegistro,
           r.Nombres + N' ' + r.Apellidos AS RevisadoPor, p.FechaRevision,
           pc.NombreOriginal, pc.ContentType, pc.Extension, pc.TamanoBytes
    FROM dbo.Pago p
    INNER JOIN dbo.Compra c ON c.CompraId = p.CompraId
    INNER JOIN dbo.Usuario u ON u.UsuarioId = c.ClienteId
    INNER JOIN dbo.PagoComprobante pc ON pc.PagoId = p.PagoId
    LEFT JOIN dbo.Usuario r ON r.UsuarioId = p.RevisadoPor
    WHERE p.PagoId = @PagoId;
    
    SELECT h.Fecha, h.EstadoAnterior, h.EstadoNuevo, h.Motivo, u.Nombres + N' ' + u.Apellidos AS Usuario
    FROM dbo.PagoHistorial h INNER JOIN dbo.Usuario u ON u.UsuarioId = h.UsuarioId
    WHERE h.PagoId = @PagoId ORDER BY h.Fecha, h.HistorialId;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Pago_ListarCliente
    @ClienteId INT, @Buscar NVARCHAR(30) = NULL, @EstadoPago NVARCHAR(12) = NULL, @Pagina INT = 1, @TamPagina INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    IF @Pagina < 1 SET @Pagina = 1;
    IF @TamPagina < 1 SET @TamPagina = 10;
    IF @TamPagina > 100 SET @TamPagina = 100;
    SELECT c.CompraId, c.Codigo, c.FechaCompra, c.Estado AS EstadoCompra,
           ISNULL(dbo.fn_ImporteVigenteCompra(c.CompraId), CAST(0 AS DECIMAL(10,2))) AS Importe,
           c.EstadoPago, lp.MotivoRechazo, COUNT(*) OVER() AS TotalRows
    FROM dbo.Compra c
    OUTER APPLY (SELECT TOP (1) p.MotivoRechazo FROM dbo.Pago p WHERE p.CompraId = c.CompraId ORDER BY p.PagoId DESC) lp
    WHERE c.ClienteId = @ClienteId AND c.Codigo IS NOT NULL
      AND (@Buscar IS NULL OR c.Codigo LIKE N'%' + @Buscar + N'%')
      AND (@EstadoPago IS NULL OR c.EstadoPago = @EstadoPago)
    ORDER BY c.FechaCompra DESC, c.CompraId DESC
    OFFSET (@Pagina - 1) * @TamPagina ROWS FETCH NEXT @TamPagina ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Pago_DetalleCompra @CompraId INT, @ClienteId INT
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT c.CompraId, c.Codigo, c.FechaCompra, c.Estado AS EstadoCompra,
           ISNULL(dbo.fn_ImporteVigenteCompra(c.CompraId), CAST(0 AS DECIMAL(10,2))) AS Importe, c.EstadoPago
    FROM dbo.Compra c WHERE c.CompraId = @CompraId AND c.ClienteId = @ClienteId;
    
    SELECT p.PagoId, p.Importe, p.MetodoPago, p.NumeroOperacion, p.FechaPago, p.Estado, p.MotivoRechazo,
           p.FechaRegistro, pc.NombreOriginal, pc.ContentType
    FROM dbo.Pago p
    INNER JOIN dbo.Compra c ON c.CompraId = p.CompraId
    INNER JOIN dbo.PagoComprobante pc ON pc.PagoId = p.PagoId
    WHERE p.CompraId = @CompraId AND c.ClienteId = @ClienteId
    ORDER BY p.PagoId DESC;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Pago_Comprobante @PagoId INT, @ClienteIdScope INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT pc.NombreArchivo, pc.NombreOriginal, pc.ContentType, pc.Extension
    FROM dbo.PagoComprobante pc
    INNER JOIN dbo.Pago p ON p.PagoId = pc.PagoId
    INNER JOIN dbo.Compra c ON c.CompraId = p.CompraId
    WHERE pc.PagoId = @PagoId AND (@ClienteIdScope IS NULL OR c.ClienteId = @ClienteIdScope);
END
GO
