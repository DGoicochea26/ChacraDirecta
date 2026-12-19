
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO
USE ChacraDirecta;
GO


CREATE OR ALTER FUNCTION dbo.fn_UnidadEntera (@Unidad NVARCHAR(15))
RETURNS BIT
AS
BEGIN
    RETURN CASE WHEN LOWER(@Unidad) IN (N'kg', N'litro') THEN 0 ELSE 1 END;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Catalogo_Listar
    @Buscar NVARCHAR(100) = NULL, @CategoriaId INT = NULL, @ZonaId INT = NULL,
    @Orden NVARCHAR(15) = NULL, @Pagina INT = 1, @TamPagina INT = 12
AS
BEGIN
    SET NOCOUNT ON;
    IF @Pagina < 1 SET @Pagina = 1;
    IF @TamPagina < 1 SET @TamPagina = 12;
    IF @TamPagina > 60 SET @TamPagina = 60;
    SELECT p.ProductoId, p.Nombre, p.UnidadMedida, p.Descripcion, p.ImagenUrl,
           c.Nombre AS Categoria, pr.NombreChacra AS Productor, pr.Ubicacion,
           d.PrecioDesde, d.StockDisponible, d.ProximoVencimiento, d.LoteIdSugerido,
           COUNT(*) OVER() AS TotalRows
    FROM dbo.Producto p
    INNER JOIN dbo.Categoria c ON c.CategoriaId = p.CategoriaId AND c.Activo = 1
    INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId AND pr.Activo = 1
    CROSS APPLY (
        SELECT MIN(l.PrecioUnitario) AS PrecioDesde, SUM(l.StockActual) AS StockDisponible,
               MIN(l.FechaVencimiento) AS ProximoVencimiento,
               (SELECT TOP (1) l2.LoteId FROM dbo.Lote l2
                 WHERE l2.ProductoId = p.ProductoId AND l2.Activo = 1
                   AND l2.FechaVencimiento >= CAST(GETDATE() AS DATE) AND l2.StockActual > 0
                 ORDER BY l2.PrecioUnitario, l2.FechaVencimiento, l2.LoteId) AS LoteIdSugerido
        FROM dbo.Lote l
        WHERE l.ProductoId = p.ProductoId AND l.Activo = 1
          AND l.FechaVencimiento >= CAST(GETDATE() AS DATE) AND l.StockActual > 0
        HAVING SUM(l.StockActual) > 0
    ) d
    WHERE p.Activo = 1
      AND (@Buscar IS NULL OR p.Nombre LIKE N'%' + @Buscar + N'%' OR pr.NombreChacra LIKE N'%' + @Buscar + N'%')
      AND (@CategoriaId IS NULL OR p.CategoriaId = @CategoriaId)
      AND (@ZonaId IS NULL OR EXISTS (SELECT 1 FROM dbo.ProductorZona pz WHERE pz.ProductorId = p.ProductorId AND pz.ZonaId = @ZonaId))
    ORDER BY CASE WHEN @Orden = N'precio_asc' THEN d.PrecioDesde END ASC,
             CASE WHEN @Orden = N'precio_desc' THEN d.PrecioDesde END DESC,
             p.Nombre, p.ProductoId
    OFFSET (@Pagina - 1) * @TamPagina ROWS FETCH NEXT @TamPagina ROWS ONLY;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Carrito_Agregar
    @ClienteId INT, @LoteId INT, @Cantidad DECIMAL(10,2)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Stock DECIMAL(10,2), @Unidad NVARCHAR(15), @Nombre NVARCHAR(100), @Msg NVARCHAR(400);

    IF @Cantidad <= 0 THROW 50100, N'La cantidad debe ser mayor que cero.', 1;

    SELECT @Stock = l.StockActual, @Unidad = p.UnidadMedida, @Nombre = p.Nombre
    FROM dbo.Lote l
    INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
    INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
    INNER JOIN dbo.Categoria c ON c.CategoriaId = p.CategoriaId
    WHERE l.LoteId = @LoteId AND l.Activo = 1 AND p.Activo = 1 AND pr.Activo = 1 AND c.Activo = 1
      AND l.FechaVencimiento >= CAST(GETDATE() AS DATE) AND l.StockActual > 0;

    IF @Stock IS NULL THROW 50101, N'El producto ya no está disponible para la venta.', 1;
    IF dbo.fn_UnidadEntera(@Unidad) = 1 AND @Cantidad <> FLOOR(@Cantidad)
        THROW 50102, N'Este producto se vende en cantidades enteras.', 1;

    BEGIN TRAN;
        DECLARE @CarritoId INT = (SELECT CarritoId FROM dbo.Carrito WITH (UPDLOCK, HOLDLOCK) WHERE ClienteId = @ClienteId);
        IF @CarritoId IS NULL
        BEGIN
            INSERT dbo.Carrito (ClienteId) VALUES (@ClienteId);
            SET @CarritoId = CAST(SCOPE_IDENTITY() AS INT);
        END

        DECLARE @Actual DECIMAL(10,2) =
            ISNULL((SELECT Cantidad FROM dbo.CarritoDetalle WHERE CarritoId = @CarritoId AND LoteId = @LoteId), 0);

        IF @Actual + @Cantidad > @Stock
        BEGIN
            SET @Msg = CONCAT(N'Stock insuficiente de ', @Nombre, N'. Disponible: ', CAST(@Stock AS NVARCHAR(20)),
                              N'; ya tienes ', CAST(@Actual AS NVARCHAR(20)), N' en tu carrito.');
            THROW 50103, @Msg, 1;
        END

        IF EXISTS (SELECT 1 FROM dbo.CarritoDetalle WHERE CarritoId = @CarritoId AND LoteId = @LoteId)
        BEGIN
            UPDATE dbo.CarritoDetalle SET Cantidad = @Actual + @Cantidad WHERE CarritoId = @CarritoId AND LoteId = @LoteId;
        END
        ELSE
        BEGIN
            INSERT dbo.CarritoDetalle (CarritoId, LoteId, Cantidad) VALUES (@CarritoId, @LoteId, @Cantidad);
        END
        UPDATE dbo.Carrito SET FechaActualizacion = SYSDATETIME() WHERE CarritoId = @CarritoId;
    COMMIT;

    SELECT CAST(COUNT(*) AS INT) AS Items FROM dbo.CarritoDetalle WHERE CarritoId = @CarritoId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Carrito_ActualizarCantidad
    @ClienteId INT, @LoteId INT, @Cantidad DECIMAL(10,2)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @CarritoId INT, @Stock DECIMAL(10,2), @Unidad NVARCHAR(15), @Nombre NVARCHAR(100), @Msg NVARCHAR(400);

    IF @Cantidad <= 0 THROW 50100, N'La cantidad debe ser mayor que cero. Para quitar el producto usa Eliminar.', 1;

    SELECT @CarritoId = d.CarritoId, @Stock = l.StockActual, @Unidad = p.UnidadMedida, @Nombre = p.Nombre
    FROM dbo.Carrito ca
    INNER JOIN dbo.CarritoDetalle d ON d.CarritoId = ca.CarritoId AND d.LoteId = @LoteId
    INNER JOIN dbo.Lote l ON l.LoteId = d.LoteId
    INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
    WHERE ca.ClienteId = @ClienteId;

    IF @CarritoId IS NULL THROW 50104, N'El producto no está en tu carrito.', 1;

    IF NOT EXISTS (
        SELECT 1 FROM dbo.Lote l
        INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
        INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
        INNER JOIN dbo.Categoria c ON c.CategoriaId = p.CategoriaId
        WHERE l.LoteId = @LoteId AND l.Activo = 1 AND p.Activo = 1 AND pr.Activo = 1 AND c.Activo = 1
          AND l.FechaVencimiento >= CAST(GETDATE() AS DATE) AND l.StockActual > 0)
        THROW 50101, N'El producto ya no está disponible. Elimínalo de tu carrito.', 1;

    IF dbo.fn_UnidadEntera(@Unidad) = 1 AND @Cantidad <> FLOOR(@Cantidad)
        THROW 50102, N'Este producto se vende en cantidades enteras.', 1;

    IF @Cantidad > @Stock
    BEGIN
        SET @Msg = CONCAT(N'Stock insuficiente de ', @Nombre, N'. Disponible: ', CAST(@Stock AS NVARCHAR(20)), N'.');
        THROW 50103, @Msg, 1;
    END

    UPDATE dbo.CarritoDetalle SET Cantidad = @Cantidad WHERE CarritoId = @CarritoId AND LoteId = @LoteId;
    UPDATE dbo.Carrito SET FechaActualizacion = SYSDATETIME() WHERE CarritoId = @CarritoId;
    SELECT CAST(COUNT(*) AS INT) AS Items FROM dbo.CarritoDetalle WHERE CarritoId = @CarritoId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Carrito_Quitar @ClienteId INT, @LoteId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DELETE d
    FROM dbo.CarritoDetalle d
    INNER JOIN dbo.Carrito ca ON ca.CarritoId = d.CarritoId
    WHERE ca.ClienteId = @ClienteId AND d.LoteId = @LoteId;
    IF @@ROWCOUNT = 0 THROW 50104, N'El producto no está en tu carrito.', 1;
    UPDATE dbo.Carrito SET FechaActualizacion = SYSDATETIME() WHERE ClienteId = @ClienteId;
    SELECT CAST(COUNT(*) AS INT) AS Items
    FROM dbo.CarritoDetalle d INNER JOIN dbo.Carrito ca ON ca.CarritoId = d.CarritoId WHERE ca.ClienteId = @ClienteId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Carrito_Vaciar @ClienteId INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE d
    FROM dbo.CarritoDetalle d INNER JOIN dbo.Carrito ca ON ca.CarritoId = d.CarritoId
    WHERE ca.ClienteId = @ClienteId;
    UPDATE dbo.Carrito SET FechaActualizacion = SYSDATETIME() WHERE ClienteId = @ClienteId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Carrito_Contar @ClienteId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(COUNT(*) AS INT) AS Items
    FROM dbo.CarritoDetalle d INNER JOIN dbo.Carrito ca ON ca.CarritoId = d.CarritoId
    WHERE ca.ClienteId = @ClienteId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Carrito_Obtener @ClienteId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT d.LoteId, p.ProductoId, p.Nombre AS Producto, p.UnidadMedida, p.ImagenUrl,
           pr.ProductorId, pr.NombreChacra AS Productor,
           d.Cantidad, l.PrecioUnitario, l.StockActual, l.FechaVencimiento,
           CASE
               WHEN l.Activo = 0 OR p.Activo = 0 OR pr.Activo = 0 OR c.Activo = 0 THEN N'Este producto ya no está disponible.'
               WHEN l.FechaVencimiento < CAST(GETDATE() AS DATE) THEN N'Este lote ya venció.'
               WHEN l.StockActual <= 0 THEN N'Producto agotado.'
               WHEN l.StockActual < d.Cantidad THEN CONCAT(N'Solo quedan ', CAST(l.StockActual AS NVARCHAR(20)), N' disponibles.')
               ELSE NULL
           END AS Problema
    FROM dbo.Carrito ca
    INNER JOIN dbo.CarritoDetalle d ON d.CarritoId = ca.CarritoId
    INNER JOIN dbo.Lote l ON l.LoteId = d.LoteId
    INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
    INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
    INNER JOIN dbo.Categoria c ON c.CategoriaId = p.CategoriaId
    WHERE ca.ClienteId = @ClienteId
    ORDER BY pr.NombreChacra, p.Nombre, l.FechaVencimiento;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Carrito_ZonasDisponibles @ClienteId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT z.ZonaId, z.Nombre, z.CostoEnvio
    FROM dbo.ZonaEntrega z
    WHERE z.Activo = 1
      AND NOT EXISTS (
            SELECT 1
            FROM dbo.Carrito ca
            INNER JOIN dbo.CarritoDetalle d ON d.CarritoId = ca.CarritoId
            INNER JOIN dbo.Lote l ON l.LoteId = d.LoteId
            INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
            WHERE ca.ClienteId = @ClienteId
              AND NOT EXISTS (SELECT 1 FROM dbo.ProductorZona pz WHERE pz.ProductorId = p.ProductorId AND pz.ZonaId = z.ZonaId))
    ORDER BY z.Nombre;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Compra_Confirmar
    @ClienteId INT, @ZonaId INT, @DireccionEntrega NVARCHAR(200), @FechaEntrega DATE,
    @ClaveIdempotencia UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Msg NVARCHAR(400), @Hoy DATE = CAST(GETDATE() AS DATE), @CompraId INT, @Codigo NVARCHAR(24),
            @Lock INT, @Recurso NVARCHAR(100), @CostoEnvio DECIMAL(8,2), @Subtotal DECIMAL(10,2);

    SET @DireccionEntrega = LTRIM(RTRIM(@DireccionEntrega));
    IF LEN(@DireccionEntrega) < 5 THROW 50110, N'Ingresa una dirección de entrega válida.', 1;
    IF @FechaEntrega < DATEADD(DAY, 1, @Hoy) OR @FechaEntrega > DATEADD(DAY, 14, @Hoy)
        THROW 50111, N'La fecha de entrega debe estar entre mañana y los próximos 14 días.', 1;

    BEGIN TRAN;
        
        SET @Recurso = CONCAT(N'compra:', CAST(@ClaveIdempotencia AS NVARCHAR(36)));
        EXEC @Lock = sp_getapplock @Resource = @Recurso, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
        IF @Lock < 0 THROW 50119, N'El sistema está ocupado. Intenta nuevamente.', 1;

        SELECT @CompraId = CompraId, @Codigo = Codigo
        FROM dbo.Compra WHERE ClaveIdempotencia = @ClaveIdempotencia AND ClienteId = @ClienteId;
        IF @CompraId IS NOT NULL
        BEGIN
            COMMIT;
            SELECT @CompraId AS CompraId, @Codigo AS Codigo, CAST(1 AS BIT) AS Repetida;
            RETURN;
        END
        IF EXISTS (SELECT 1 FROM dbo.Compra WHERE ClaveIdempotencia = @ClaveIdempotencia)
            THROW 50112, N'Solicitud no válida.', 1;

        SELECT @CostoEnvio = CostoEnvio FROM dbo.ZonaEntrega WHERE ZonaId = @ZonaId AND Activo = 1;
        IF @CostoEnvio IS NULL THROW 50113, N'La zona de entrega no es válida.', 1;

        CREATE TABLE #Items (
            LoteId INT NOT NULL PRIMARY KEY, ProductorId INT NOT NULL, Producto NVARCHAR(100) NOT NULL,
            Chacra NVARCHAR(100) NOT NULL, Cantidad DECIMAL(10,2) NOT NULL,
            Precio DECIMAL(10,2) NULL, Problema NVARCHAR(300) NULL);

        INSERT #Items (LoteId, ProductorId, Producto, Chacra, Cantidad)
        SELECT d.LoteId, p.ProductorId, p.Nombre, pr.NombreChacra, d.Cantidad
        FROM dbo.Carrito ca
        INNER JOIN dbo.CarritoDetalle d ON d.CarritoId = ca.CarritoId
        INNER JOIN dbo.Lote l ON l.LoteId = d.LoteId
        INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
        INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
        WHERE ca.ClienteId = @ClienteId;

        IF NOT EXISTS (SELECT 1 FROM #Items) THROW 50114, N'Tu carrito está vacío.', 1;

        
        UPDATE i
           SET Precio = l.PrecioUnitario,
               Problema = CASE
                   WHEN l.Activo = 0 OR p.Activo = 0 OR pr.Activo = 0 OR c.Activo = 0
                        THEN CONCAT(i.Producto, N' ya no está disponible.')
                   WHEN l.FechaVencimiento < @Hoy THEN CONCAT(i.Producto, N': el lote ya venció.')
                   WHEN l.FechaVencimiento < @FechaEntrega
                        THEN CONCAT(i.Producto, N': el lote vence antes de la fecha de entrega elegida.')
                   WHEN l.StockActual < i.Cantidad
                        THEN CONCAT(N'Stock insuficiente de ', i.Producto, N'. Disponible: ', CAST(l.StockActual AS NVARCHAR(20)), N'.')
                   WHEN NOT EXISTS (SELECT 1 FROM dbo.ProductorZona pz WHERE pz.ProductorId = i.ProductorId AND pz.ZonaId = @ZonaId)
                        THEN CONCAT(i.Chacra, N' no reparte en la zona elegida.')
                   ELSE NULL END
        FROM #Items i
        INNER JOIN dbo.Lote l WITH (UPDLOCK, ROWLOCK) ON l.LoteId = i.LoteId
        INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
        INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
        INNER JOIN dbo.Categoria c ON c.CategoriaId = p.CategoriaId;

        SELECT TOP (1) @Msg = Problema FROM #Items WHERE Problema IS NOT NULL ORDER BY LoteId;
        IF @Msg IS NOT NULL THROW 50115, @Msg, 1;

        SELECT @Subtotal = SUM(Cantidad * Precio) FROM #Items;

        INSERT dbo.Compra (ClienteId, ZonaId, DireccionEntrega, FechaEntrega, Subtotal, CostoEnvio, Total, FechaCompra, Estado, ClaveIdempotencia)
        VALUES (@ClienteId, @ZonaId, @DireccionEntrega, @FechaEntrega, @Subtotal, @CostoEnvio, @Subtotal + @CostoEnvio,
                SYSDATETIME(), 'Confirmada', @ClaveIdempotencia);
        SET @CompraId = CAST(SCOPE_IDENTITY() AS INT);
        SET @Codigo = CONCAT(N'CD-', CONVERT(NVARCHAR(8), @Hoy, 112), N'-', RIGHT(CONCAT(N'000000', @CompraId), 6));
        UPDATE dbo.Compra SET Codigo = @Codigo WHERE CompraId = @CompraId;

        
        CREATE TABLE #Map (ProductorId INT NOT NULL, PedidoId INT NOT NULL);
        INSERT dbo.Pedido (CompraId, ProductorId, Subtotal, Estado, Codigo, FechaActualizacion)
        OUTPUT inserted.ProductorId, inserted.PedidoId INTO #Map (ProductorId, PedidoId)
        SELECT @CompraId, s.ProductorId, s.Sub, 'Pendiente', CONCAT(@Codigo, N'-P', s.Seq), SYSDATETIME()
        FROM (SELECT ProductorId, SUM(Cantidad * Precio) AS Sub, ROW_NUMBER() OVER (ORDER BY ProductorId) AS Seq
              FROM #Items GROUP BY ProductorId) s;

        
        INSERT dbo.PedidoDetalle (PedidoId, LoteId, Cantidad, PrecioUnitario)
        SELECT m.PedidoId, i.LoteId, i.Cantidad, i.Precio
        FROM #Items i INNER JOIN #Map m ON m.ProductorId = i.ProductorId;

        
        UPDATE l SET StockActual = l.StockActual - i.Cantidad
        FROM dbo.Lote l INNER JOIN #Items i ON i.LoteId = l.LoteId;

        INSERT dbo.LoteMovimiento (LoteId, Tipo, Cantidad, StockResultante, Motivo, UsuarioId)
        SELECT i.LoteId, 'Venta', -i.Cantidad, l.StockActual, CONCAT(N'Compra ', @Codigo), @ClienteId
        FROM #Items i INNER JOIN dbo.Lote l ON l.LoteId = i.LoteId;

        INSERT dbo.PedidoEstadoHistorial (PedidoId, EstadoAnterior, EstadoNuevo, Motivo, UsuarioId)
        SELECT PedidoId, NULL, 'Pendiente', N'Pedido registrado', @ClienteId FROM #Map;

        
        DELETE d FROM dbo.CarritoDetalle d INNER JOIN dbo.Carrito ca ON ca.CarritoId = d.CarritoId WHERE ca.ClienteId = @ClienteId;
        UPDATE dbo.Carrito SET FechaActualizacion = SYSDATETIME() WHERE ClienteId = @ClienteId;
    COMMIT;

    SELECT @CompraId AS CompraId, @Codigo AS Codigo, CAST(0 AS BIT) AS Repetida;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Compra_RecalcularEstado @CompraId INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE c
       SET Estado = CASE
            WHEN NOT EXISTS (SELECT 1 FROM dbo.Pedido p WHERE p.CompraId = c.CompraId AND p.Estado NOT IN ('Rechazado', 'Cancelado'))
                 THEN 'Cancelada'
            WHEN NOT EXISTS (SELECT 1 FROM dbo.Pedido p WHERE p.CompraId = c.CompraId AND p.Estado NOT IN ('Entregado', 'Rechazado', 'Cancelado'))
                 THEN 'Entregada'
            ELSE 'Confirmada' END
    FROM dbo.Compra c WHERE c.CompraId = @CompraId;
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

    BEGIN TRAN;
        SELECT @Actual = Estado, @CompraId = CompraId, @Codigo = Codigo
        FROM dbo.Pedido WITH (UPDLOCK, ROWLOCK)
        WHERE PedidoId = @PedidoId AND ProductorId = @ProductorId;

        IF @Actual IS NULL THROW 50122, N'El pedido no existe o no te pertenece.', 1;

        IF NOT ((@Actual = N'Pendiente' AND @NuevoEstado IN (N'Aceptado', N'Rechazado'))
             OR (@Actual = N'Aceptado'  AND @NuevoEstado IN (N'Preparado', N'Cancelado'))
             OR (@Actual = N'Preparado' AND @NuevoEstado IN (N'Entregado', N'Cancelado')))
        BEGIN
            SET @Msg = CONCAT(N'No se puede cambiar un pedido de "', @Actual, N'" a "', @NuevoEstado, N'".');
            THROW 50123, @Msg, 1;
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

CREATE OR ALTER PROCEDURE dbo.usp_Pedido_Resumen
    @ProductorId INT = NULL, @Desde DATE = NULL, @Hasta DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        CAST(ISNULL(SUM(CASE WHEN p.Estado = 'Pendiente' THEN 1 ELSE 0 END), 0) AS INT) AS Pendientes,
        CAST(ISNULL(SUM(CASE WHEN p.Estado IN ('Aceptado', 'Preparado') THEN 1 ELSE 0 END), 0) AS INT) AS EnProceso,
        CAST(ISNULL(SUM(CASE WHEN p.Estado = 'Entregado' THEN 1 ELSE 0 END), 0) AS INT) AS Entregados,
        CAST(ISNULL(SUM(CASE WHEN p.Estado IN ('Rechazado', 'Cancelado') THEN 1 ELSE 0 END), 0) AS INT) AS Cerrados,
        ISNULL(SUM(CASE WHEN p.Estado IN ('Aceptado', 'Preparado', 'Entregado') THEN p.Subtotal ELSE 0 END), 0) AS ImporteVendido
    FROM dbo.Pedido p
    INNER JOIN dbo.Compra c ON c.CompraId = p.CompraId
    WHERE (@ProductorId IS NULL OR p.ProductorId = @ProductorId)
      AND (@Desde IS NULL OR CAST(c.FechaCompra AS DATE) >= @Desde)
      AND (@Hasta IS NULL OR CAST(c.FechaCompra AS DATE) <= @Hasta);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Pedido_Detalle @PedidoId INT, @ProductorIdScope INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT p.PedidoId, p.Codigo, c.Codigo AS CompraCodigo, c.FechaCompra, c.FechaEntrega, c.DireccionEntrega,
           z.Nombre AS Zona, u.Nombres + N' ' + u.Apellidos AS Cliente, u.Email AS ClienteEmail,
           u.Telefono AS ClienteTelefono, pr.NombreChacra AS Productor, p.Subtotal, p.Estado, p.Motivo,
           p.FechaActualizacion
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


CREATE OR ALTER PROCEDURE dbo.usp_Compra_ListarCliente
    @ClienteId INT, @Buscar NVARCHAR(30) = NULL, @Estado NVARCHAR(20) = NULL, @Pagina INT = 1, @TamPagina INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    IF @Pagina < 1 SET @Pagina = 1;
    IF @TamPagina < 1 SET @TamPagina = 10;
    IF @TamPagina > 100 SET @TamPagina = 100;
    SELECT c.CompraId, c.Codigo, c.FechaCompra, c.FechaEntrega, z.Nombre AS Zona, c.Total,
           CASE WHEN x.Activos IS NULL THEN CAST(0 AS DECIMAL(10,2)) ELSE x.Activos + c.CostoEnvio END AS TotalVigente,
           c.Estado,
           (SELECT COUNT(*) FROM dbo.Pedido p WHERE p.CompraId = c.CompraId) AS PedidosTotal,
           (SELECT COUNT(*) FROM dbo.Pedido p WHERE p.CompraId = c.CompraId AND p.Estado = 'Entregado') AS PedidosEntregados,
           COUNT(*) OVER() AS TotalRows
    FROM dbo.Compra c
    INNER JOIN dbo.ZonaEntrega z ON z.ZonaId = c.ZonaId
    OUTER APPLY (SELECT SUM(p.Subtotal) AS Activos FROM dbo.Pedido p
                 WHERE p.CompraId = c.CompraId AND p.Estado NOT IN ('Rechazado', 'Cancelado')) x
    WHERE c.ClienteId = @ClienteId AND c.Codigo IS NOT NULL
      AND (@Buscar IS NULL OR c.Codigo LIKE N'%' + @Buscar + N'%')
      AND (@Estado IS NULL OR c.Estado = @Estado)
    ORDER BY c.FechaCompra DESC, c.CompraId DESC
    OFFSET (@Pagina - 1) * @TamPagina ROWS FETCH NEXT @TamPagina ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Compra_DetalleCliente @CompraId INT, @ClienteId INT
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT c.CompraId, c.Codigo, c.FechaCompra, c.FechaEntrega, c.DireccionEntrega, z.Nombre AS Zona,
           c.Subtotal, c.CostoEnvio, c.Total,
           CASE WHEN x.Activos IS NULL THEN CAST(0 AS DECIMAL(10,2)) ELSE x.Activos + c.CostoEnvio END AS TotalVigente,
           c.Estado
    FROM dbo.Compra c
    INNER JOIN dbo.ZonaEntrega z ON z.ZonaId = c.ZonaId
    OUTER APPLY (SELECT SUM(p.Subtotal) AS Activos FROM dbo.Pedido p
                 WHERE p.CompraId = c.CompraId AND p.Estado NOT IN ('Rechazado', 'Cancelado')) x
    WHERE c.CompraId = @CompraId AND c.ClienteId = @ClienteId;
    
    SELECT p.PedidoId, p.Codigo, pr.NombreChacra AS Productor, pr.Ubicacion, p.Subtotal, p.Estado, p.Motivo, p.FechaActualizacion
    FROM dbo.Pedido p
    INNER JOIN dbo.Compra c ON c.CompraId = p.CompraId
    INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
    WHERE p.CompraId = @CompraId AND c.ClienteId = @ClienteId
    ORDER BY p.PedidoId;
    
    SELECT d.PedidoId, pd.Nombre AS Producto, pd.UnidadMedida, pd.ImagenUrl, d.Cantidad, d.PrecioUnitario, d.Importe
    FROM dbo.PedidoDetalle d
    INNER JOIN dbo.Pedido p ON p.PedidoId = d.PedidoId
    INNER JOIN dbo.Compra c ON c.CompraId = p.CompraId
    INNER JOIN dbo.Lote l ON l.LoteId = d.LoteId
    INNER JOIN dbo.Producto pd ON pd.ProductoId = l.ProductoId
    WHERE p.CompraId = @CompraId AND c.ClienteId = @ClienteId
    ORDER BY d.PedidoId, pd.Nombre;
END
GO
