
USE ChacraDirecta;
GO


CREATE OR ALTER FUNCTION dbo.fn_EstadoLote (@Activo BIT, @FechaVencimiento DATE, @Stock DECIMAL(10,2))
RETURNS NVARCHAR(12)
AS
BEGIN
    RETURN CASE
        WHEN @Activo = 0 THEN N'Inactivo'
        WHEN @FechaVencimiento < CAST(GETDATE() AS DATE) THEN N'Vencido'
        WHEN @Stock <= 0 THEN N'Agotado'
        WHEN @FechaVencimiento <= DATEADD(DAY, 2, CAST(GETDATE() AS DATE)) THEN N'Por vencer'
        ELSE N'Vigente'
    END;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Usuario_ObtenerPorEmail
    @Email NVARCHAR(120)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.UsuarioId, u.RolId, r.Nombre AS Rol, u.Nombres, u.Apellidos,
           u.Email, u.PasswordHash, u.Activo, p.ProductorId
    FROM dbo.Usuario u
    INNER JOIN dbo.Rol r ON r.RolId = u.RolId
    LEFT JOIN dbo.Productor p ON p.UsuarioId = u.UsuarioId
    WHERE u.Email = @Email;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Rol_Listar
AS
BEGIN
    SET NOCOUNT ON;
    SELECT RolId AS Id, Nombre FROM dbo.Rol ORDER BY RolId;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Categoria_Listar
    @Buscar NVARCHAR(60) = NULL, @Activo BIT = NULL, @Pagina INT = 1, @TamPagina INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    IF @Pagina < 1 SET @Pagina = 1;
    IF @TamPagina < 1 SET @TamPagina = 10;
    IF @TamPagina > 100 SET @TamPagina = 100;
    SELECT c.CategoriaId, c.Nombre, c.Activo,
           (SELECT COUNT(*) FROM dbo.Producto p WHERE p.CategoriaId = c.CategoriaId) AS TotalProductos,
           COUNT(*) OVER() AS TotalRows
    FROM dbo.Categoria c
    WHERE (@Buscar IS NULL OR c.Nombre LIKE N'%' + @Buscar + N'%')
      AND (@Activo IS NULL OR c.Activo = @Activo)
    ORDER BY c.Nombre
    OFFSET (@Pagina - 1) * @TamPagina ROWS FETCH NEXT @TamPagina ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Categoria_Obtener @CategoriaId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT c.CategoriaId, c.Nombre, c.Activo,
           (SELECT COUNT(*) FROM dbo.Producto p WHERE p.CategoriaId = c.CategoriaId) AS TotalProductos,
           1 AS TotalRows
    FROM dbo.Categoria c WHERE c.CategoriaId = @CategoriaId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Categoria_Guardar
    @CategoriaId INT = NULL, @Nombre NVARCHAR(60), @Activo BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Nombre = LTRIM(RTRIM(@Nombre));
    IF @Nombre = N'' THROW 50030, N'El nombre es obligatorio.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Categoria WHERE Nombre = @Nombre AND (@CategoriaId IS NULL OR CategoriaId <> @CategoriaId))
        THROW 50031, N'Ya existe una categoría con ese nombre.', 1;

    IF @CategoriaId IS NULL
    BEGIN
        INSERT dbo.Categoria (Nombre, Activo) VALUES (@Nombre, @Activo);
        SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
    END
    ELSE
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Categoria WHERE CategoriaId = @CategoriaId)
            THROW 50032, N'La categoría no existe.', 1;
        UPDATE dbo.Categoria SET Nombre = @Nombre, Activo = @Activo WHERE CategoriaId = @CategoriaId;
        SELECT @CategoriaId AS Id;
    END
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Categoria_CambiarEstado @CategoriaId INT, @Activo BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Categoria SET Activo = @Activo WHERE CategoriaId = @CategoriaId;
    IF @@ROWCOUNT = 0 THROW 50032, N'La categoría no existe.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Categoria_Eliminar @CategoriaId INT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM dbo.Producto WHERE CategoriaId = @CategoriaId)
        THROW 50033, N'No se puede eliminar: la categoría tiene productos asociados. Desactívala en su lugar.', 1;
    DELETE FROM dbo.Categoria WHERE CategoriaId = @CategoriaId;
    IF @@ROWCOUNT = 0 THROW 50032, N'La categoría no existe.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Categoria_ListarCombo
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CategoriaId AS Id, Nombre FROM dbo.Categoria WHERE Activo = 1 ORDER BY Nombre;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Zona_Listar
    @Buscar NVARCHAR(60) = NULL, @Activo BIT = NULL, @Pagina INT = 1, @TamPagina INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    IF @Pagina < 1 SET @Pagina = 1;
    IF @TamPagina < 1 SET @TamPagina = 10;
    IF @TamPagina > 100 SET @TamPagina = 100;
    SELECT z.ZonaId, z.Nombre, z.CostoEnvio, z.Activo,
           (SELECT COUNT(*) FROM dbo.ProductorZona pz WHERE pz.ZonaId = z.ZonaId) AS TotalProductores,
           COUNT(*) OVER() AS TotalRows
    FROM dbo.ZonaEntrega z
    WHERE (@Buscar IS NULL OR z.Nombre LIKE N'%' + @Buscar + N'%')
      AND (@Activo IS NULL OR z.Activo = @Activo)
    ORDER BY z.Nombre
    OFFSET (@Pagina - 1) * @TamPagina ROWS FETCH NEXT @TamPagina ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Zona_Obtener @ZonaId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT z.ZonaId, z.Nombre, z.CostoEnvio, z.Activo,
           (SELECT COUNT(*) FROM dbo.ProductorZona pz WHERE pz.ZonaId = z.ZonaId) AS TotalProductores,
           1 AS TotalRows
    FROM dbo.ZonaEntrega z WHERE z.ZonaId = @ZonaId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Zona_Guardar
    @ZonaId INT = NULL, @Nombre NVARCHAR(60), @CostoEnvio DECIMAL(8,2), @Activo BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Nombre = LTRIM(RTRIM(@Nombre));
    IF @Nombre = N'' THROW 50070, N'El nombre es obligatorio.', 1;
    IF @CostoEnvio < 0 THROW 50071, N'El costo de envío no puede ser negativo.', 1;
    IF EXISTS (SELECT 1 FROM dbo.ZonaEntrega WHERE Nombre = @Nombre AND (@ZonaId IS NULL OR ZonaId <> @ZonaId))
        THROW 50072, N'Ya existe una zona con ese nombre.', 1;

    IF @ZonaId IS NULL
    BEGIN
        INSERT dbo.ZonaEntrega (Nombre, CostoEnvio, Activo) VALUES (@Nombre, @CostoEnvio, @Activo);
        SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
    END
    ELSE
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.ZonaEntrega WHERE ZonaId = @ZonaId)
            THROW 50073, N'La zona no existe.', 1;
        UPDATE dbo.ZonaEntrega SET Nombre = @Nombre, CostoEnvio = @CostoEnvio, Activo = @Activo WHERE ZonaId = @ZonaId;
        SELECT @ZonaId AS Id;
    END
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Zona_CambiarEstado @ZonaId INT, @Activo BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.ZonaEntrega SET Activo = @Activo WHERE ZonaId = @ZonaId;
    IF @@ROWCOUNT = 0 THROW 50073, N'La zona no existe.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Zona_Eliminar @ZonaId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF EXISTS (SELECT 1 FROM dbo.Compra WHERE ZonaId = @ZonaId)
        THROW 50074, N'No se puede eliminar: la zona tiene compras registradas. Desactívala en su lugar.', 1;
    BEGIN TRAN;
        DELETE FROM dbo.ProductorZona WHERE ZonaId = @ZonaId;
        DELETE FROM dbo.ZonaEntrega WHERE ZonaId = @ZonaId;
        IF @@ROWCOUNT = 0 THROW 50073, N'La zona no existe.', 1;
    COMMIT;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Zona_ListarCombo
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ZonaId AS Id, Nombre FROM dbo.ZonaEntrega WHERE Activo = 1 ORDER BY Nombre;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Producto_Listar
    @Buscar NVARCHAR(100) = NULL, @CategoriaId INT = NULL, @ProductorId INT = NULL,
    @Activo BIT = NULL, @Pagina INT = 1, @TamPagina INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    IF @Pagina < 1 SET @Pagina = 1;
    IF @TamPagina < 1 SET @TamPagina = 10;
    IF @TamPagina > 100 SET @TamPagina = 100;
    SELECT p.ProductoId, p.Nombre, p.UnidadMedida, p.Descripcion, p.ImagenUrl,
           p.CategoriaId, c.Nombre AS Categoria,
           p.ProductorId, pr.NombreChacra AS Productor, p.Activo,
           d.PrecioDesde, ISNULL(d.StockDisponible, 0) AS StockDisponible,
           COUNT(*) OVER() AS TotalRows
    FROM dbo.Producto p
    INNER JOIN dbo.Categoria c ON c.CategoriaId = p.CategoriaId
    INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
    OUTER APPLY (
        SELECT MIN(l.PrecioUnitario) AS PrecioDesde, SUM(l.StockActual) AS StockDisponible
        FROM dbo.Lote l
        WHERE l.ProductoId = p.ProductoId AND l.Activo = 1
          AND l.FechaVencimiento >= CAST(GETDATE() AS DATE) AND l.StockActual > 0
    ) d
    WHERE (@Buscar IS NULL OR p.Nombre LIKE N'%' + @Buscar + N'%' OR pr.NombreChacra LIKE N'%' + @Buscar + N'%')
      AND (@CategoriaId IS NULL OR p.CategoriaId = @CategoriaId)
      AND (@ProductorId IS NULL OR p.ProductorId = @ProductorId)
      AND (@Activo IS NULL OR p.Activo = @Activo)
    ORDER BY p.Nombre, p.ProductoId
    OFFSET (@Pagina - 1) * @TamPagina ROWS FETCH NEXT @TamPagina ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Producto_Obtener @ProductoId INT, @ProductorIdScope INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.ProductoId, p.Nombre, p.UnidadMedida, p.Descripcion, p.ImagenUrl,
           p.CategoriaId, c.Nombre AS Categoria,
           p.ProductorId, pr.NombreChacra AS Productor, p.Activo,
           CAST(NULL AS DECIMAL(10,2)) AS PrecioDesde, CAST(0 AS DECIMAL(10,2)) AS StockDisponible,
           1 AS TotalRows
    FROM dbo.Producto p
    INNER JOIN dbo.Categoria c ON c.CategoriaId = p.CategoriaId
    INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
    WHERE p.ProductoId = @ProductoId AND (@ProductorIdScope IS NULL OR p.ProductorId = @ProductorIdScope);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Producto_Guardar
    @ProductoId INT = NULL, @ProductorId INT, @CategoriaId INT, @Nombre NVARCHAR(100),
    @UnidadMedida NVARCHAR(15), @Descripcion NVARCHAR(300) = NULL, @ImagenUrl NVARCHAR(300) = NULL,
    @Activo BIT = 1, @ProductorIdScope INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Nombre = LTRIM(RTRIM(@Nombre));
    SET @Descripcion = NULLIF(LTRIM(RTRIM(@Descripcion)), N'');
    SET @ImagenUrl = NULLIF(LTRIM(RTRIM(@ImagenUrl)), N'');
    IF @Nombre = N'' THROW 50040, N'El nombre es obligatorio.', 1;
    IF LTRIM(RTRIM(ISNULL(@UnidadMedida, N''))) = N'' THROW 50041, N'La unidad de medida es obligatoria.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.Categoria WHERE CategoriaId = @CategoriaId)
        THROW 50042, N'La categoría seleccionada no existe.', 1;

    IF @ProductoId IS NULL
    BEGIN
        IF @ProductorIdScope IS NOT NULL AND @ProductorId <> @ProductorIdScope
            THROW 50020, N'No tienes permiso para registrar productos de otro productor.', 1;
        IF NOT EXISTS (SELECT 1 FROM dbo.Productor WHERE ProductorId = @ProductorId AND Activo = 1)
            THROW 50043, N'El productor seleccionado no existe o está inactivo.', 1;
        IF EXISTS (SELECT 1 FROM dbo.Producto WHERE ProductorId = @ProductorId AND Nombre = @Nombre)
            THROW 50044, N'Ese productor ya tiene un producto con ese nombre.', 1;
        INSERT dbo.Producto (ProductorId, CategoriaId, Nombre, UnidadMedida, Descripcion, ImagenUrl, Activo)
        VALUES (@ProductorId, @CategoriaId, @Nombre, @UnidadMedida, @Descripcion, @ImagenUrl, @Activo);
        SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id;
    END
    ELSE
    BEGIN
        DECLARE @Dueno INT = (SELECT ProductorId FROM dbo.Producto WHERE ProductoId = @ProductoId);
        IF @Dueno IS NULL THROW 50045, N'El producto no existe.', 1;
        IF @ProductorIdScope IS NOT NULL AND @Dueno <> @ProductorIdScope
            THROW 50020, N'No tienes permiso para modificar este producto.', 1;
        IF EXISTS (SELECT 1 FROM dbo.Producto WHERE ProductorId = @Dueno AND Nombre = @Nombre AND ProductoId <> @ProductoId)
            THROW 50044, N'Ese productor ya tiene un producto con ese nombre.', 1;
        UPDATE dbo.Producto
           SET CategoriaId = @CategoriaId, Nombre = @Nombre, UnidadMedida = @UnidadMedida,
               Descripcion = @Descripcion, ImagenUrl = @ImagenUrl, Activo = @Activo
         WHERE ProductoId = @ProductoId;
        SELECT @ProductoId AS Id;
    END
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Producto_CambiarEstado @ProductoId INT, @Activo BIT, @ProductorIdScope INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Producto SET Activo = @Activo
     WHERE ProductoId = @ProductoId AND (@ProductorIdScope IS NULL OR ProductorId = @ProductorIdScope);
    IF @@ROWCOUNT = 0 THROW 50045, N'El producto no existe o no tienes permiso sobre él.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Producto_Eliminar @ProductoId INT, @ProductorIdScope INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM dbo.Producto WHERE ProductoId = @ProductoId AND (@ProductorIdScope IS NULL OR ProductorId = @ProductorIdScope))
        THROW 50045, N'El producto no existe o no tienes permiso sobre él.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Lote WHERE ProductoId = @ProductoId)
        THROW 50046, N'No se puede eliminar: el producto tiene lotes registrados. Desactívalo en su lugar.', 1;
    DELETE FROM dbo.Producto WHERE ProductoId = @ProductoId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Producto_ListarCombo @ProductorIdScope INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.ProductoId AS Id, p.Nombre + N' (' + pr.NombreChacra + N')' AS Nombre
    FROM dbo.Producto p
    INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
    WHERE p.Activo = 1 AND (@ProductorIdScope IS NULL OR p.ProductorId = @ProductorIdScope)
    ORDER BY p.Nombre;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Lote_Listar
    @Buscar NVARCHAR(100) = NULL, @ProductoId INT = NULL, @ProductorId INT = NULL,
    @Estado NVARCHAR(12) = NULL, @Pagina INT = 1, @TamPagina INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    IF @Pagina < 1 SET @Pagina = 1;
    IF @TamPagina < 1 SET @TamPagina = 10;
    IF @TamPagina > 100 SET @TamPagina = 100;
    SELECT l.LoteId, l.ProductoId, p.Nombre AS Producto, p.UnidadMedida,
           pr.ProductorId, pr.NombreChacra AS Productor,
           l.FechaCosecha, l.FechaVencimiento, l.PrecioUnitario, l.StockInicial, l.StockActual, l.Activo,
           dbo.fn_EstadoLote(l.Activo, l.FechaVencimiento, l.StockActual) AS Estado,
           COUNT(*) OVER() AS TotalRows
    FROM dbo.Lote l
    INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
    INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
    WHERE (@Buscar IS NULL OR p.Nombre LIKE N'%' + @Buscar + N'%' OR pr.NombreChacra LIKE N'%' + @Buscar + N'%')
      AND (@ProductoId IS NULL OR l.ProductoId = @ProductoId)
      AND (@ProductorId IS NULL OR p.ProductorId = @ProductorId)
      AND (@Estado IS NULL OR dbo.fn_EstadoLote(l.Activo, l.FechaVencimiento, l.StockActual) = @Estado)
    ORDER BY l.FechaCosecha DESC, l.LoteId DESC
    OFFSET (@Pagina - 1) * @TamPagina ROWS FETCH NEXT @TamPagina ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Lote_Obtener @LoteId INT, @ProductorIdScope INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT l.LoteId, l.ProductoId, p.Nombre AS Producto, p.UnidadMedida,
           pr.ProductorId, pr.NombreChacra AS Productor,
           l.FechaCosecha, l.FechaVencimiento, l.PrecioUnitario, l.StockInicial, l.StockActual, l.Activo,
           dbo.fn_EstadoLote(l.Activo, l.FechaVencimiento, l.StockActual) AS Estado,
           1 AS TotalRows
    FROM dbo.Lote l
    INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
    INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
    WHERE l.LoteId = @LoteId AND (@ProductorIdScope IS NULL OR p.ProductorId = @ProductorIdScope);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Lote_Guardar
    @LoteId INT = NULL, @ProductoId INT, @FechaCosecha DATE, @FechaVencimiento DATE,
    @PrecioUnitario DECIMAL(10,2), @Stock DECIMAL(10,2) = NULL, @Activo BIT = 1,
    @UsuarioId INT, @ProductorIdScope INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @PrecioUnitario <= 0 THROW 50050, N'El precio unitario debe ser mayor que cero.', 1;
    IF @FechaVencimiento < @FechaCosecha THROW 50051, N'La fecha de vencimiento no puede ser anterior a la de cosecha.', 1;
    IF @FechaCosecha > CAST(GETDATE() AS DATE) THROW 50052, N'La fecha de cosecha no puede ser futura.', 1;

    IF @LoteId IS NULL
    BEGIN
        DECLARE @Dueno INT = (SELECT ProductorId FROM dbo.Producto WHERE ProductoId = @ProductoId);
        IF @Dueno IS NULL THROW 50045, N'El producto no existe.', 1;
        IF @ProductorIdScope IS NOT NULL AND @Dueno <> @ProductorIdScope
            THROW 50020, N'No tienes permiso para registrar lotes de otro productor.', 1;
        IF @Stock IS NULL OR @Stock < 0 THROW 50053, N'Indica una cantidad inicial válida (0 o más).', 1;
        BEGIN TRAN;
            INSERT dbo.Lote (ProductoId, FechaCosecha, FechaVencimiento, PrecioUnitario, StockInicial, StockActual, Activo)
            VALUES (@ProductoId, @FechaCosecha, @FechaVencimiento, @PrecioUnitario, @Stock, @Stock, @Activo);
            DECLARE @NuevoId INT = CAST(SCOPE_IDENTITY() AS INT);
            INSERT dbo.LoteMovimiento (LoteId, Tipo, Cantidad, StockResultante, Motivo, UsuarioId)
            VALUES (@NuevoId, 'Ingreso', @Stock, @Stock, N'Registro inicial del lote', @UsuarioId);
        COMMIT;
        SELECT @NuevoId AS Id;
    END
    ELSE
    BEGIN
        IF NOT EXISTS (
            SELECT 1 FROM dbo.Lote l INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
            WHERE l.LoteId = @LoteId AND (@ProductorIdScope IS NULL OR p.ProductorId = @ProductorIdScope))
            THROW 50054, N'El lote no existe o no tienes permiso sobre él.', 1;
        UPDATE dbo.Lote
           SET FechaCosecha = @FechaCosecha, FechaVencimiento = @FechaVencimiento,
               PrecioUnitario = @PrecioUnitario, Activo = @Activo
         WHERE LoteId = @LoteId;
        SELECT @LoteId AS Id;
    END
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Lote_AjustarStock
    @LoteId INT, @Tipo NVARCHAR(15), @Cantidad DECIMAL(10,2), @Motivo NVARCHAR(200) = NULL,
    @UsuarioId INT, @ProductorIdScope INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Motivo = NULLIF(LTRIM(RTRIM(@Motivo)), N'');
    IF @Tipo NOT IN ('Ingreso', 'Merma', 'Ajuste') THROW 50055, N'Tipo de movimiento no válido.', 1;
    IF @Tipo IN ('Merma', 'Ajuste') AND @Motivo IS NULL THROW 50056, N'Indica el motivo del movimiento.', 1;
    IF @Tipo IN ('Ingreso', 'Merma') AND @Cantidad <= 0 THROW 50057, N'La cantidad debe ser mayor que cero.', 1;
    IF @Tipo = 'Ajuste' AND @Cantidad < 0 THROW 50057, N'La cantidad no puede ser negativa.', 1;

    BEGIN TRAN;
        DECLARE @Actual DECIMAL(10,2), @Inicial DECIMAL(10,2), @Nuevo DECIMAL(10,2), @Delta DECIMAL(10,2);
        SELECT @Actual = l.StockActual, @Inicial = l.StockInicial
        FROM dbo.Lote l WITH (UPDLOCK, ROWLOCK)
        INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
        WHERE l.LoteId = @LoteId AND (@ProductorIdScope IS NULL OR p.ProductorId = @ProductorIdScope);

        IF @Actual IS NULL THROW 50054, N'El lote no existe o no tienes permiso sobre él.', 1;

        IF @Tipo = 'Ingreso'
        BEGIN
            SET @Nuevo = @Actual + @Cantidad; SET @Inicial = @Inicial + @Cantidad; SET @Delta = @Cantidad;
        END
        ELSE IF @Tipo = 'Merma'
        BEGIN
            IF @Cantidad > @Actual THROW 50058, N'La merma excede el stock actual del lote.', 1;
            SET @Nuevo = @Actual - @Cantidad; SET @Delta = -@Cantidad;
        END
        ELSE
        BEGIN
            SET @Nuevo = @Cantidad; SET @Delta = @Cantidad - @Actual;
            IF @Nuevo > @Inicial SET @Inicial = @Nuevo;
        END

        UPDATE dbo.Lote SET StockActual = @Nuevo, StockInicial = @Inicial WHERE LoteId = @LoteId;
        INSERT dbo.LoteMovimiento (LoteId, Tipo, Cantidad, StockResultante, Motivo, UsuarioId)
        VALUES (@LoteId, @Tipo, @Delta, @Nuevo, @Motivo, @UsuarioId);
    COMMIT;
    SELECT @Nuevo AS StockActual;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Lote_Historial @LoteId INT, @ProductorIdScope INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT m.MovimientoId, m.Fecha, m.Tipo, m.Cantidad, m.StockResultante, m.Motivo,
           ISNULL(u.Nombres + N' ' + u.Apellidos, N'Sistema') AS Usuario
    FROM dbo.LoteMovimiento m
    INNER JOIN dbo.Lote l ON l.LoteId = m.LoteId
    INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
    LEFT JOIN dbo.Usuario u ON u.UsuarioId = m.UsuarioId
    WHERE m.LoteId = @LoteId AND (@ProductorIdScope IS NULL OR p.ProductorId = @ProductorIdScope)
    ORDER BY m.Fecha DESC, m.MovimientoId DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Lote_CambiarEstado @LoteId INT, @Activo BIT, @ProductorIdScope INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE l SET l.Activo = @Activo
    FROM dbo.Lote l INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
    WHERE l.LoteId = @LoteId AND (@ProductorIdScope IS NULL OR p.ProductorId = @ProductorIdScope);
    IF @@ROWCOUNT = 0 THROW 50054, N'El lote no existe o no tienes permiso sobre él.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Lote_Eliminar @LoteId INT, @ProductorIdScope INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF NOT EXISTS (
        SELECT 1 FROM dbo.Lote l INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
        WHERE l.LoteId = @LoteId AND (@ProductorIdScope IS NULL OR p.ProductorId = @ProductorIdScope))
        THROW 50054, N'El lote no existe o no tienes permiso sobre él.', 1;
    IF EXISTS (SELECT 1 FROM dbo.PedidoDetalle WHERE LoteId = @LoteId)
        THROW 50059, N'No se puede eliminar: el lote tiene ventas registradas. Desactívalo en su lugar.', 1;
    BEGIN TRAN;
        DELETE FROM dbo.LoteMovimiento WHERE LoteId = @LoteId;
        DELETE FROM dbo.Lote WHERE LoteId = @LoteId;
    COMMIT;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Productor_Listar
    @Buscar NVARCHAR(100) = NULL, @ZonaId INT = NULL, @Activo BIT = NULL, @Pagina INT = 1, @TamPagina INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    IF @Pagina < 1 SET @Pagina = 1;
    IF @TamPagina < 1 SET @TamPagina = 10;
    IF @TamPagina > 100 SET @TamPagina = 100;
    SELECT pr.ProductorId, pr.UsuarioId, pr.NombreChacra, pr.Ubicacion, pr.Descripcion, pr.Activo,
           u.Nombres + N' ' + u.Apellidos AS Responsable, u.Email,
           (SELECT COUNT(*) FROM dbo.Producto p WHERE p.ProductorId = pr.ProductorId) AS TotalProductos,
           ISNULL((SELECT STRING_AGG(z.Nombre, N', ') WITHIN GROUP (ORDER BY z.Nombre)
                   FROM dbo.ProductorZona pz INNER JOIN dbo.ZonaEntrega z ON z.ZonaId = pz.ZonaId
                   WHERE pz.ProductorId = pr.ProductorId), N'') AS Zonas,
           CAST(N'' AS NVARCHAR(MAX)) AS ZonasIds,
           COUNT(*) OVER() AS TotalRows
    FROM dbo.Productor pr
    INNER JOIN dbo.Usuario u ON u.UsuarioId = pr.UsuarioId
    WHERE (@Buscar IS NULL OR pr.NombreChacra LIKE N'%' + @Buscar + N'%' OR u.Nombres LIKE N'%' + @Buscar + N'%'
           OR u.Apellidos LIKE N'%' + @Buscar + N'%' OR pr.Ubicacion LIKE N'%' + @Buscar + N'%')
      AND (@ZonaId IS NULL OR EXISTS (SELECT 1 FROM dbo.ProductorZona pz WHERE pz.ProductorId = pr.ProductorId AND pz.ZonaId = @ZonaId))
      AND (@Activo IS NULL OR pr.Activo = @Activo)
    ORDER BY pr.NombreChacra
    OFFSET (@Pagina - 1) * @TamPagina ROWS FETCH NEXT @TamPagina ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Productor_Obtener @ProductorId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT pr.ProductorId, pr.UsuarioId, pr.NombreChacra, pr.Ubicacion, pr.Descripcion, pr.Activo,
           u.Nombres + N' ' + u.Apellidos AS Responsable, u.Email,
           (SELECT COUNT(*) FROM dbo.Producto p WHERE p.ProductorId = pr.ProductorId) AS TotalProductos,
           N'' AS Zonas,
           ISNULL((SELECT STRING_AGG(CAST(pz.ZonaId AS NVARCHAR(10)), N',') FROM dbo.ProductorZona pz
                   WHERE pz.ProductorId = pr.ProductorId), N'') AS ZonasIds,
           1 AS TotalRows
    FROM dbo.Productor pr INNER JOIN dbo.Usuario u ON u.UsuarioId = pr.UsuarioId
    WHERE pr.ProductorId = @ProductorId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Productor_Actualizar
    @ProductorId INT, @NombreChacra NVARCHAR(100), @Ubicacion NVARCHAR(120),
    @Descripcion NVARCHAR(300) = NULL, @Activo BIT = 1, @ZonasIds NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @NombreChacra = LTRIM(RTRIM(@NombreChacra));
    SET @Ubicacion = LTRIM(RTRIM(@Ubicacion));
    IF @NombreChacra = N'' OR @Ubicacion = N'' THROW 50061, N'Indica el nombre de la chacra y su ubicación.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.Productor WHERE ProductorId = @ProductorId)
        THROW 50080, N'El productor no existe.', 1;
    BEGIN TRAN;
        UPDATE dbo.Productor
           SET NombreChacra = @NombreChacra, Ubicacion = @Ubicacion,
               Descripcion = NULLIF(LTRIM(RTRIM(@Descripcion)), N''), Activo = @Activo
         WHERE ProductorId = @ProductorId;
        DELETE FROM dbo.ProductorZona WHERE ProductorId = @ProductorId;
        INSERT dbo.ProductorZona (ProductorId, ZonaId)
        SELECT DISTINCT @ProductorId, z.ZonaId
        FROM dbo.ZonaEntrega z
        INNER JOIN (SELECT TRY_CAST(value AS INT) AS ZonaId FROM STRING_SPLIT(@ZonasIds, N',')) s ON s.ZonaId = z.ZonaId;
    COMMIT;
    SELECT @ProductorId AS Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Productor_CambiarEstado @ProductorId INT, @Activo BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Productor SET Activo = @Activo WHERE ProductorId = @ProductorId;
    IF @@ROWCOUNT = 0 THROW 50080, N'El productor no existe.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Productor_ListarCombo
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ProductorId AS Id, NombreChacra AS Nombre FROM dbo.Productor WHERE Activo = 1 ORDER BY NombreChacra;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_UsuarioAdmin_Listar
    @Buscar NVARCHAR(120) = NULL, @RolId INT = NULL, @Activo BIT = NULL, @Pagina INT = 1, @TamPagina INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    IF @Pagina < 1 SET @Pagina = 1;
    IF @TamPagina < 1 SET @TamPagina = 10;
    IF @TamPagina > 100 SET @TamPagina = 100;
    SELECT u.UsuarioId, u.RolId, r.Nombre AS Rol, u.Nombres, u.Apellidos, u.Email, u.Telefono, u.Activo,
           u.FechaRegistro, pr.ProductorId, pr.NombreChacra, pr.Ubicacion,
           CAST(NULL AS NVARCHAR(300)) AS DescripcionChacra, CAST(N'' AS NVARCHAR(MAX)) AS ZonasIds,
           COUNT(*) OVER() AS TotalRows
    FROM dbo.Usuario u
    INNER JOIN dbo.Rol r ON r.RolId = u.RolId
    LEFT JOIN dbo.Productor pr ON pr.UsuarioId = u.UsuarioId
    WHERE (@Buscar IS NULL OR u.Nombres LIKE N'%' + @Buscar + N'%' OR u.Apellidos LIKE N'%' + @Buscar + N'%'
           OR u.Email LIKE N'%' + @Buscar + N'%')
      AND (@RolId IS NULL OR u.RolId = @RolId)
      AND (@Activo IS NULL OR u.Activo = @Activo)
    ORDER BY u.Apellidos, u.Nombres
    OFFSET (@Pagina - 1) * @TamPagina ROWS FETCH NEXT @TamPagina ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_UsuarioAdmin_Obtener @UsuarioId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.UsuarioId, u.RolId, r.Nombre AS Rol, u.Nombres, u.Apellidos, u.Email, u.Telefono, u.Activo,
           u.FechaRegistro, pr.ProductorId, pr.NombreChacra, pr.Ubicacion, pr.Descripcion AS DescripcionChacra,
           ISNULL((SELECT STRING_AGG(CAST(pz.ZonaId AS NVARCHAR(10)), N',') FROM dbo.ProductorZona pz
                   WHERE pz.ProductorId = pr.ProductorId), N'') AS ZonasIds,
           1 AS TotalRows
    FROM dbo.Usuario u
    INNER JOIN dbo.Rol r ON r.RolId = u.RolId
    LEFT JOIN dbo.Productor pr ON pr.UsuarioId = u.UsuarioId
    WHERE u.UsuarioId = @UsuarioId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_UsuarioAdmin_Guardar
    @UsuarioId INT = NULL, @RolId INT, @Nombres NVARCHAR(80), @Apellidos NVARCHAR(80),
    @Email NVARCHAR(120), @PasswordHash NVARCHAR(200) = NULL, @Telefono NVARCHAR(20) = NULL,
    @Activo BIT = 1, @NombreChacra NVARCHAR(100) = NULL, @Ubicacion NVARCHAR(120) = NULL,
    @DescripcionChacra NVARCHAR(300) = NULL, @ZonasIds NVARCHAR(MAX) = NULL, @ActorId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET @Nombres = LTRIM(RTRIM(@Nombres));
    SET @Apellidos = LTRIM(RTRIM(@Apellidos));
    SET @Email = LOWER(LTRIM(RTRIM(@Email)));
    SET @Telefono = NULLIF(LTRIM(RTRIM(@Telefono)), N'');
    SET @NombreChacra = NULLIF(LTRIM(RTRIM(@NombreChacra)), N'');
    SET @Ubicacion = NULLIF(LTRIM(RTRIM(@Ubicacion)), N'');

    DECLARE @RolNombre NVARCHAR(30) = (SELECT Nombre FROM dbo.Rol WHERE RolId = @RolId);
    IF @RolNombre IS NULL THROW 50060, N'El rol seleccionado no es válido.', 1;
    IF @Nombres = N'' OR @Apellidos = N'' THROW 50067, N'Nombres y apellidos son obligatorios.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Usuario WHERE Email = @Email AND (@UsuarioId IS NULL OR UsuarioId <> @UsuarioId))
        THROW 50001, N'El correo ya está registrado.', 1;
    IF @RolNombre = N'Productor' AND (@NombreChacra IS NULL OR @Ubicacion IS NULL)
        THROW 50061, N'Para un productor indica el nombre de la chacra y su ubicación.', 1;

    BEGIN TRAN;
        DECLARE @PId INT;
        IF @UsuarioId IS NULL
        BEGIN
            IF @PasswordHash IS NULL THROW 50062, N'La contraseña es obligatoria para un usuario nuevo.', 1;
            INSERT dbo.Usuario (RolId, Nombres, Apellidos, Email, PasswordHash, Telefono, Activo)
            VALUES (@RolId, @Nombres, @Apellidos, @Email, @PasswordHash, @Telefono, @Activo);
            SET @UsuarioId = CAST(SCOPE_IDENTITY() AS INT);
        END
        ELSE
        BEGIN
            DECLARE @RolPrevio NVARCHAR(30) = (SELECT r.Nombre FROM dbo.Usuario u INNER JOIN dbo.Rol r ON r.RolId = u.RolId WHERE u.UsuarioId = @UsuarioId);
            DECLARE @RolIdPrevio INT = (SELECT RolId FROM dbo.Usuario WHERE UsuarioId = @UsuarioId);
            IF @RolPrevio IS NULL THROW 50065, N'El usuario no existe.', 1;
            IF @UsuarioId = @ActorId AND (@Activo = 0 OR @RolId <> @RolIdPrevio)
                THROW 50063, N'No puedes desactivarte ni cambiar tu propio rol.', 1;
            IF @RolPrevio = N'Productor' AND @RolNombre <> N'Productor'
               AND EXISTS (SELECT 1 FROM dbo.Producto p INNER JOIN dbo.Productor x ON x.ProductorId = p.ProductorId WHERE x.UsuarioId = @UsuarioId)
                THROW 50064, N'El productor tiene productos registrados; no se puede cambiar su rol.', 1;
            UPDATE dbo.Usuario
               SET RolId = @RolId, Nombres = @Nombres, Apellidos = @Apellidos, Email = @Email, Telefono = @Telefono,
                   Activo = @Activo, PasswordHash = ISNULL(@PasswordHash, PasswordHash)
             WHERE UsuarioId = @UsuarioId;
        END

        SELECT @PId = ProductorId FROM dbo.Productor WHERE UsuarioId = @UsuarioId;
        IF @RolNombre = N'Productor'
        BEGIN
            IF @PId IS NULL
            BEGIN
                INSERT dbo.Productor (UsuarioId, NombreChacra, Ubicacion, Descripcion, Activo)
                VALUES (@UsuarioId, @NombreChacra, @Ubicacion, NULLIF(LTRIM(RTRIM(@DescripcionChacra)), N''), @Activo);
                SET @PId = CAST(SCOPE_IDENTITY() AS INT);
            END
            ELSE
                UPDATE dbo.Productor
                   SET NombreChacra = @NombreChacra, Ubicacion = @Ubicacion,
                       Descripcion = NULLIF(LTRIM(RTRIM(@DescripcionChacra)), N''), Activo = @Activo
                 WHERE ProductorId = @PId;

            DELETE FROM dbo.ProductorZona WHERE ProductorId = @PId;
            INSERT dbo.ProductorZona (ProductorId, ZonaId)
            SELECT DISTINCT @PId, z.ZonaId
            FROM dbo.ZonaEntrega z
            INNER JOIN (SELECT TRY_CAST(value AS INT) AS ZonaId FROM STRING_SPLIT(@ZonasIds, N',')) s ON s.ZonaId = z.ZonaId;
        END
        ELSE IF @PId IS NOT NULL
        BEGIN
            DELETE FROM dbo.ProductorZona WHERE ProductorId = @PId;
            UPDATE dbo.Productor SET Activo = 0 WHERE ProductorId = @PId;
        END
    COMMIT;
    SELECT @UsuarioId AS Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_UsuarioAdmin_CambiarEstado @UsuarioId INT, @Activo BIT, @ActorId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @UsuarioId = @ActorId AND @Activo = 0 THROW 50063, N'No puedes desactivarte a ti mismo.', 1;
    BEGIN TRAN;
        UPDATE dbo.Usuario SET Activo = @Activo WHERE UsuarioId = @UsuarioId;
        IF @@ROWCOUNT = 0 THROW 50065, N'El usuario no existe.', 1;
        UPDATE dbo.Productor SET Activo = @Activo WHERE UsuarioId = @UsuarioId;
    COMMIT;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_UsuarioAdmin_Eliminar @UsuarioId INT, @ActorId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @UsuarioId = @ActorId THROW 50063, N'No puedes eliminar tu propia cuenta.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE UsuarioId = @UsuarioId) THROW 50065, N'El usuario no existe.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Compra WHERE ClienteId = @UsuarioId)
        THROW 50066, N'No se puede eliminar: el usuario tiene compras registradas. Desactívalo en su lugar.', 1;
    IF EXISTS (SELECT 1 FROM dbo.LoteMovimiento WHERE UsuarioId = @UsuarioId)
        THROW 50066, N'No se puede eliminar: el usuario registró movimientos de lotes. Desactívalo en su lugar.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Producto p INNER JOIN dbo.Productor x ON x.ProductorId = p.ProductorId WHERE x.UsuarioId = @UsuarioId)
        THROW 50064, N'No se puede eliminar: el productor tiene productos. Desactívalo en su lugar.', 1;
    BEGIN TRAN;
        DELETE FROM dbo.ProductorZona WHERE ProductorId IN (SELECT ProductorId FROM dbo.Productor WHERE UsuarioId = @UsuarioId);
        DELETE FROM dbo.Productor WHERE UsuarioId = @UsuarioId;
        DELETE FROM dbo.Usuario WHERE UsuarioId = @UsuarioId;
    COMMIT;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Catalogo_Listar
    @Buscar NVARCHAR(100) = NULL, @CategoriaId INT = NULL, @Pagina INT = 1, @TamPagina INT = 12
AS
BEGIN
    SET NOCOUNT ON;
    IF @Pagina < 1 SET @Pagina = 1;
    IF @TamPagina < 1 SET @TamPagina = 12;
    IF @TamPagina > 60 SET @TamPagina = 60;
    SELECT p.ProductoId, p.Nombre, p.UnidadMedida, p.Descripcion, p.ImagenUrl,
           c.Nombre AS Categoria, pr.NombreChacra AS Productor, pr.Ubicacion,
           d.PrecioDesde, d.StockDisponible, d.ProximoVencimiento,
           COUNT(*) OVER() AS TotalRows
    FROM dbo.Producto p
    INNER JOIN dbo.Categoria c ON c.CategoriaId = p.CategoriaId AND c.Activo = 1
    INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId AND pr.Activo = 1
    CROSS APPLY (
        SELECT MIN(l.PrecioUnitario) AS PrecioDesde, SUM(l.StockActual) AS StockDisponible,
               MIN(l.FechaVencimiento) AS ProximoVencimiento
        FROM dbo.Lote l
        WHERE l.ProductoId = p.ProductoId AND l.Activo = 1
          AND l.FechaVencimiento >= CAST(GETDATE() AS DATE) AND l.StockActual > 0
        HAVING SUM(l.StockActual) > 0
    ) d
    WHERE p.Activo = 1
      AND (@Buscar IS NULL OR p.Nombre LIKE N'%' + @Buscar + N'%' OR pr.NombreChacra LIKE N'%' + @Buscar + N'%')
      AND (@CategoriaId IS NULL OR p.CategoriaId = @CategoriaId)
    ORDER BY p.Nombre, p.ProductoId
    OFFSET (@Pagina - 1) * @TamPagina ROWS FETCH NEXT @TamPagina ROWS ONLY;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Catalogo_Detalle @ProductoId INT
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT p.ProductoId, p.Nombre, p.UnidadMedida, p.Descripcion, p.ImagenUrl, c.Nombre AS Categoria,
           pr.NombreChacra AS Productor, pr.Ubicacion, pr.Descripcion AS DescripcionProductor
    FROM dbo.Producto p
    INNER JOIN dbo.Categoria c ON c.CategoriaId = p.CategoriaId AND c.Activo = 1
    INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId AND pr.Activo = 1
    WHERE p.ProductoId = @ProductoId AND p.Activo = 1;
    
    SELECT l.LoteId, l.FechaCosecha, l.FechaVencimiento, l.PrecioUnitario, l.StockActual,
           dbo.fn_EstadoLote(l.Activo, l.FechaVencimiento, l.StockActual) AS Estado
    FROM dbo.Lote l
    WHERE l.ProductoId = @ProductoId AND l.Activo = 1
      AND l.FechaVencimiento >= CAST(GETDATE() AS DATE) AND l.StockActual > 0
    ORDER BY l.FechaVencimiento, l.LoteId;
    
    SELECT z.Nombre, z.CostoEnvio
    FROM dbo.Producto p
    INNER JOIN dbo.ProductorZona pz ON pz.ProductorId = p.ProductorId
    INNER JOIN dbo.ZonaEntrega z ON z.ZonaId = pz.ZonaId AND z.Activo = 1
    WHERE p.ProductoId = @ProductoId
    ORDER BY z.Nombre;
END
GO


CREATE OR ALTER PROCEDURE dbo.usp_Dashboard_Admin
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Hoy DATE = CAST(GETDATE() AS DATE);
    
    SELECT
        (SELECT COUNT(*) FROM dbo.Usuario WHERE Activo = 1) AS UsuariosActivos,
        (SELECT COUNT(*) FROM dbo.Productor WHERE Activo = 1) AS ProductoresActivos,
        (SELECT COUNT(*) FROM dbo.Producto WHERE Activo = 1) AS ProductosActivos,
        (SELECT COUNT(*) FROM dbo.Categoria WHERE Activo = 1) AS CategoriasActivas,
        (SELECT COUNT(*) FROM dbo.ZonaEntrega WHERE Activo = 1) AS ZonasActivas,
        (SELECT COUNT(*) FROM dbo.Lote WHERE Activo = 1 AND FechaVencimiento >= @Hoy AND StockActual > 0) AS LotesVigentes,
        (SELECT COUNT(*) FROM dbo.Lote WHERE Activo = 1 AND StockActual > 0
                AND FechaVencimiento BETWEEN @Hoy AND DATEADD(DAY, 2, @Hoy)) AS LotesPorVencer,
        ISNULL((SELECT SUM(StockActual * PrecioUnitario) FROM dbo.Lote
                WHERE Activo = 1 AND FechaVencimiento >= @Hoy AND StockActual > 0), 0) AS ValorInventario;
    
    SELECT c.Nombre, COUNT(p.ProductoId) AS Total
    FROM dbo.Categoria c LEFT JOIN dbo.Producto p ON p.CategoriaId = c.CategoriaId AND p.Activo = 1
    WHERE c.Activo = 1 GROUP BY c.Nombre ORDER BY Total DESC, c.Nombre;
    
    SELECT r.Nombre, COUNT(u.UsuarioId) AS Total
    FROM dbo.Rol r LEFT JOIN dbo.Usuario u ON u.RolId = r.RolId AND u.Activo = 1
    GROUP BY r.Nombre, r.RolId ORDER BY r.RolId;
    
    SELECT TOP (6) l.LoteId, p.Nombre AS Producto, pr.NombreChacra AS Productor, l.FechaVencimiento, l.StockActual, p.UnidadMedida
    FROM dbo.Lote l
    INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
    INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
    WHERE l.Activo = 1 AND l.StockActual > 0 AND l.FechaVencimiento BETWEEN @Hoy AND DATEADD(DAY, 3, @Hoy)
    ORDER BY l.FechaVencimiento, l.LoteId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Dashboard_Productor @ProductorId INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Hoy DATE = CAST(GETDATE() AS DATE);
    
    SELECT NombreChacra, Ubicacion, Descripcion FROM dbo.Productor WHERE ProductorId = @ProductorId;
    
    SELECT
        (SELECT COUNT(*) FROM dbo.Producto WHERE ProductorId = @ProductorId AND Activo = 1) AS ProductosActivos,
        (SELECT COUNT(*) FROM dbo.Lote l INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
          WHERE p.ProductorId = @ProductorId AND l.Activo = 1 AND l.FechaVencimiento >= @Hoy AND l.StockActual > 0) AS LotesVigentes,
        (SELECT COUNT(*) FROM dbo.Lote l INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
          WHERE p.ProductorId = @ProductorId AND l.Activo = 1 AND l.StockActual > 0
            AND l.FechaVencimiento BETWEEN @Hoy AND DATEADD(DAY, 2, @Hoy)) AS LotesPorVencer,
        (SELECT COUNT(*) FROM dbo.Producto p WHERE p.ProductorId = @ProductorId AND p.Activo = 1
            AND NOT EXISTS (SELECT 1 FROM dbo.Lote l WHERE l.ProductoId = p.ProductoId AND l.Activo = 1
                            AND l.FechaVencimiento >= @Hoy AND l.StockActual > 0)) AS ProductosSinStock,
        ISNULL((SELECT SUM(l.StockActual * l.PrecioUnitario) FROM dbo.Lote l INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
                WHERE p.ProductorId = @ProductorId AND l.Activo = 1 AND l.FechaVencimiento >= @Hoy AND l.StockActual > 0), 0) AS ValorInventario;
    
    SELECT z.Nombre, z.CostoEnvio
    FROM dbo.ProductorZona pz INNER JOIN dbo.ZonaEntrega z ON z.ZonaId = pz.ZonaId
    WHERE pz.ProductorId = @ProductorId ORDER BY z.Nombre;
    
    SELECT TOP (6) l.LoteId, p.Nombre AS Producto, pr.NombreChacra AS Productor, l.FechaVencimiento, l.StockActual, p.UnidadMedida
    FROM dbo.Lote l
    INNER JOIN dbo.Producto p ON p.ProductoId = l.ProductoId
    INNER JOIN dbo.Productor pr ON pr.ProductorId = p.ProductorId
    WHERE p.ProductorId = @ProductorId AND l.Activo = 1 AND l.StockActual > 0
      AND l.FechaVencimiento BETWEEN @Hoy AND DATEADD(DAY, 3, @Hoy)
    ORDER BY l.FechaVencimiento, l.LoteId;
    
    SELECT TOP (10) p.Nombre, p.UnidadMedida, ISNULL(SUM(l.StockActual), 0) AS Total
    FROM dbo.Producto p
    LEFT JOIN dbo.Lote l ON l.ProductoId = p.ProductoId AND l.Activo = 1 AND l.FechaVencimiento >= @Hoy
    WHERE p.ProductorId = @ProductorId AND p.Activo = 1
    GROUP BY p.Nombre, p.UnidadMedida ORDER BY Total DESC, p.Nombre;
END
GO
