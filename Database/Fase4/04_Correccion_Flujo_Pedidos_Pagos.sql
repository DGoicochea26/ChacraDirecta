
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO
USE ChacraDirecta;
GO


CREATE OR ALTER FUNCTION dbo.fn_CompraModalidadPago (@CompraId INT)
RETURNS NVARCHAR(20)
AS
BEGIN
    RETURN N'Anticipado';
END
GO


CREATE OR ALTER FUNCTION dbo.fn_CompraPagoAprobado (@CompraId INT)
RETURNS BIT
AS
BEGIN
    RETURN CASE WHEN EXISTS (SELECT 1 FROM dbo.Pago WHERE CompraId = @CompraId AND Estado = N'Aprobado') THEN 1 ELSE 0 END;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Pedido_CambiarEstado
    @PedidoId INT, @NuevoEstado NVARCHAR(20), @Motivo NVARCHAR(200) = NULL, @UsuarioId INT, @ProductorId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Actual NVARCHAR(20), @CompraId INT, @Codigo NVARCHAR(30), @Msg NVARCHAR(400);
    SET @Motivo = NULLIF(LTRIM(RTRIM(@Motivo)), N'');

    IF @NuevoEstado NOT IN (N'Aceptado', N'Rechazado', N'Preparado', N'Entregado', N'Cancelado')
        THROW 50120, N'El estado solicitado no es válido.', 1;
    IF @NuevoEstado IN (N'Rechazado', N'Cancelado') AND @Motivo IS NULL
        THROW 50121, N'Indica el motivo del rechazo o cancelación.', 1;

    
    IF NOT EXISTS (SELECT 1 FROM dbo.Productor pr INNER JOIN dbo.Usuario u ON u.UsuarioId = pr.UsuarioId
                   WHERE pr.ProductorId = @ProductorId AND pr.UsuarioId = @UsuarioId AND u.Activo = 1)
        THROW 50125, N'Solo el productor del pedido puede cambiar su estado.', 1;

    BEGIN TRAN;
        SELECT @Actual = Estado, @CompraId = CompraId, @Codigo = Codigo
        FROM dbo.Pedido WITH (UPDLOCK, ROWLOCK)
        WHERE PedidoId = @PedidoId AND ProductorId = @ProductorId;

        IF @Actual IS NULL THROW 50122, N'El pedido no existe o no te pertenece.', 1;

        IF NOT ((@Actual = N'Pendiente' AND @NuevoEstado IN (N'Aceptado', N'Rechazado'))
             OR (@Actual = N'Aceptado'  AND @NuevoEstado IN (N'Preparado', N'Cancelado'))
             OR (@Actual = N'Preparado' AND @NuevoEstado IN (N'Entregado', N'Cancelado')))
        BEGIN
            SET @Msg = CASE WHEN @NuevoEstado = N'Entregado'
                            THEN CONCAT(N'No se puede marcar como entregado un pedido que no ha sido enviado (estado actual: "', @Actual, N'").')
                            ELSE CONCAT(N'No se puede cambiar un pedido de "', @Actual, N'" a "', @NuevoEstado, N'".') END;
            THROW 50123, @Msg, 1;
        END

        
        
        IF @NuevoEstado IN (N'Preparado', N'Entregado')
           AND dbo.fn_CompraModalidadPago(@CompraId) <> N'ContraEntrega'
           AND dbo.fn_CompraPagoAprobado(@CompraId) = 0
        BEGIN
            SET @Msg = CASE WHEN @NuevoEstado = N'Entregado'
                            THEN N'No se puede marcar como entregado: el pago aún no está aprobado por el administrador.'
                            ELSE N'No se puede enviar el pedido: el administrador todavía no ha aprobado el pago.' END;
            THROW 50124, @Msg, 1;
        END

        IF @NuevoEstado IN (N'Rechazado', N'Cancelado')
        BEGIN
            UPDATE l
               SET StockActual = l.StockActual + d.Cantidad,
                   StockInicial = CASE WHEN l.StockActual + d.Cantidad > l.StockInicial
                                       THEN l.StockActual + d.Cantidad ELSE l.StockInicial END
            FROM dbo.Lote l INNER JOIN dbo.PedidoDetalle d ON d.LoteId = l.LoteId
            WHERE d.PedidoId = @PedidoId;

            INSERT dbo.LoteMovimiento (LoteId, Tipo, Cantidad, StockResultante, Motivo, UsuarioId)
            SELECT d.LoteId, 'Anulacion', d.Cantidad, l.StockActual,
                   CONCAT(N'Pedido ', @Codigo, N' ', LOWER(@NuevoEstado)), @UsuarioId
            FROM dbo.PedidoDetalle d INNER JOIN dbo.Lote l ON l.LoteId = d.LoteId
            WHERE d.PedidoId = @PedidoId;
        END

        UPDATE dbo.Pedido
           SET Estado = @NuevoEstado,
               Motivo = CASE WHEN @NuevoEstado IN (N'Rechazado', N'Cancelado') THEN @Motivo ELSE Motivo END,
               FechaActualizacion = SYSDATETIME()
         WHERE PedidoId = @PedidoId;

        INSERT dbo.PedidoEstadoHistorial (PedidoId, EstadoAnterior, EstadoNuevo, Motivo, UsuarioId)
        VALUES (@PedidoId, @Actual, @NuevoEstado, @Motivo, @UsuarioId);

        EXEC dbo.usp_Compra_RecalcularEstado @CompraId = @CompraId;
    COMMIT;

    SELECT @NuevoEstado AS Estado;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Pedido_Listar
    @Buscar NVARCHAR(100) = NULL, @Estado NVARCHAR(20) = NULL, @Desde DATE = NULL, @Hasta DATE = NULL,
    @ProductorId INT = NULL, @Pagina INT = 1, @TamPagina INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    IF @Pagina < 1 SET @Pagina = 1;
    IF @TamPagina < 1 SET @TamPagina = 10;
    IF @TamPagina > 100 SET @TamPagina = 100;
    SELECT p.PedidoId, p.Codigo, c.Codigo AS CompraCodigo, c.FechaCompra, c.FechaEntrega, z.Nombre AS Zona,
           u.Nombres + N' ' + u.Apellidos AS Cliente, pr.NombreChacra AS Productor,
           p.Subtotal, p.Estado, p.Motivo, ISNULL(x.Productos, N'') AS Productos,
           c.EstadoPago, dbo.fn_CompraModalidadPago(c.CompraId) AS ModalidadPago,
           COUNT(*) OVER() AS TotalRows
    FROM dbo.Pedido p
    INNER JOIN dbo.Compra c ON c.CompraId = p.CompraId
    INNER JOIN dbo.Usuario u ON u.UsuarioId = c.ClienteId
    INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
    INNER JOIN dbo.ZonaEntrega z ON z.ZonaId = c.ZonaId
    OUTER APPLY (
        SELECT STRING_AGG(CONCAT(pd.Nombre, N' ×', FORMAT(d.Cantidad, '0.##', 'en-US')), N', ') AS Productos
        FROM dbo.PedidoDetalle d
        INNER JOIN dbo.Lote l ON l.LoteId = d.LoteId
        INNER JOIN dbo.Producto pd ON pd.ProductoId = l.ProductoId
        WHERE d.PedidoId = p.PedidoId
    ) x
    WHERE (@Buscar IS NULL OR p.Codigo LIKE N'%' + @Buscar + N'%' OR c.Codigo LIKE N'%' + @Buscar + N'%'
           OR u.Nombres LIKE N'%' + @Buscar + N'%' OR u.Apellidos LIKE N'%' + @Buscar + N'%')
      AND (@Estado IS NULL OR p.Estado = @Estado)
      AND (@Desde IS NULL OR CAST(c.FechaCompra AS DATE) >= @Desde)
      AND (@Hasta IS NULL OR CAST(c.FechaCompra AS DATE) <= @Hasta)
      AND (@ProductorId IS NULL OR p.ProductorId = @ProductorId)
    ORDER BY c.FechaCompra DESC, p.PedidoId DESC
    OFFSET (@Pagina - 1) * @TamPagina ROWS FETCH NEXT @TamPagina ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Pedido_Detalle @PedidoId INT, @ProductorIdScope INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT p.PedidoId, p.Codigo, c.Codigo AS CompraCodigo, c.FechaCompra, c.FechaEntrega, c.DireccionEntrega,
           z.Nombre AS Zona, u.Nombres + N' ' + u.Apellidos AS Cliente, u.Email AS ClienteEmail,
           u.Telefono AS ClienteTelefono, pr.NombreChacra AS Productor, p.Subtotal, p.Estado, p.Motivo,
           p.FechaActualizacion, c.EstadoPago, dbo.fn_CompraModalidadPago(c.CompraId) AS ModalidadPago
    FROM dbo.Pedido p
    INNER JOIN dbo.Compra c ON c.CompraId = p.CompraId
    INNER JOIN dbo.Usuario u ON u.UsuarioId = c.ClienteId
    INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
    INNER JOIN dbo.ZonaEntrega z ON z.ZonaId = c.ZonaId
    WHERE p.PedidoId = @PedidoId AND (@ProductorIdScope IS NULL OR p.ProductorId = @ProductorIdScope);
    
    SELECT d.DetalleId, pd.Nombre AS Producto, pd.UnidadMedida, l.FechaCosecha, d.Cantidad, d.PrecioUnitario, d.Importe
    FROM dbo.PedidoDetalle d
    INNER JOIN dbo.Pedido p ON p.PedidoId = d.PedidoId
    INNER JOIN dbo.Lote l ON l.LoteId = d.LoteId
    INNER JOIN dbo.Producto pd ON pd.ProductoId = l.ProductoId
    WHERE d.PedidoId = @PedidoId AND (@ProductorIdScope IS NULL OR p.ProductorId = @ProductorIdScope)
    ORDER BY pd.Nombre;
    
    SELECT h.Fecha, h.EstadoAnterior, h.EstadoNuevo, h.Motivo, ISNULL(u.Nombres + N' ' + u.Apellidos, N'Sistema') AS Usuario
    FROM dbo.PedidoEstadoHistorial h
    INNER JOIN dbo.Pedido p ON p.PedidoId = h.PedidoId
    LEFT JOIN dbo.Usuario u ON u.UsuarioId = h.UsuarioId
    WHERE h.PedidoId = @PedidoId AND (@ProductorIdScope IS NULL OR p.ProductorId = @ProductorIdScope)
    ORDER BY h.Fecha, h.HistorialId;
END
GO
