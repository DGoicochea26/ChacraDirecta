
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO
USE ChacraDirecta;
GO


IF COL_LENGTH('dbo.Compra', 'Codigo') IS NULL
    ALTER TABLE dbo.Compra ADD Codigo NVARCHAR(24) NULL;
IF COL_LENGTH('dbo.Compra', 'ClaveIdempotencia') IS NULL
    ALTER TABLE dbo.Compra ADD ClaveIdempotencia UNIQUEIDENTIFIER NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Compra_Codigo' AND object_id = OBJECT_ID('dbo.Compra'))
    CREATE UNIQUE INDEX UX_Compra_Codigo ON dbo.Compra(Codigo) WHERE Codigo IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Compra_Clave' AND object_id = OBJECT_ID('dbo.Compra'))
    CREATE UNIQUE INDEX UX_Compra_Clave ON dbo.Compra(ClaveIdempotencia) WHERE ClaveIdempotencia IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Compra_Fecha' AND object_id = OBJECT_ID('dbo.Compra'))
    CREATE INDEX IX_Compra_Fecha ON dbo.Compra(FechaCompra DESC);
GO


IF COL_LENGTH('dbo.Pedido', 'Codigo') IS NULL
    ALTER TABLE dbo.Pedido ADD Codigo NVARCHAR(30) NULL;
IF COL_LENGTH('dbo.Pedido', 'Motivo') IS NULL
    ALTER TABLE dbo.Pedido ADD Motivo NVARCHAR(200) NULL;
IF COL_LENGTH('dbo.Pedido', 'FechaActualizacion') IS NULL
    ALTER TABLE dbo.Pedido ADD FechaActualizacion DATETIME2 NOT NULL CONSTRAINT DF_Pedido_FechaAct DEFAULT SYSDATETIME();
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Pedido_Codigo' AND object_id = OBJECT_ID('dbo.Pedido'))
    CREATE UNIQUE INDEX UX_Pedido_Codigo ON dbo.Pedido(Codigo) WHERE Codigo IS NOT NULL;
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = 'CK_Pedido_Estado' AND parent_object_id = OBJECT_ID('dbo.Pedido')
             AND definition NOT LIKE '%Aceptado%')
BEGIN
    ALTER TABLE dbo.Pedido DROP CONSTRAINT CK_Pedido_Estado;
    ALTER TABLE dbo.Pedido ADD CONSTRAINT CK_Pedido_Estado
        CHECK (Estado IN ('Pendiente','Aceptado','Preparado','Entregado','Rechazado','Cancelado'));
END
GO


IF OBJECT_ID('dbo.Carrito', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Carrito (
        CarritoId           INT IDENTITY(1,1) CONSTRAINT PK_Carrito PRIMARY KEY,
        ClienteId           INT NOT NULL CONSTRAINT UQ_Carrito_Cliente UNIQUE
                            CONSTRAINT FK_Carrito_Cliente REFERENCES dbo.Usuario(UsuarioId),
        FechaCreacion       DATETIME2 NOT NULL CONSTRAINT DF_Carrito_Creacion DEFAULT SYSDATETIME(),
        FechaActualizacion  DATETIME2 NOT NULL CONSTRAINT DF_Carrito_Act DEFAULT SYSDATETIME()
    );
END
GO

IF OBJECT_ID('dbo.CarritoDetalle', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CarritoDetalle (
        CarritoDetalleId INT IDENTITY(1,1) CONSTRAINT PK_CarritoDetalle PRIMARY KEY,
        CarritoId        INT NOT NULL CONSTRAINT FK_CarritoDet_Carrito REFERENCES dbo.Carrito(CarritoId),
        LoteId           INT NOT NULL CONSTRAINT FK_CarritoDet_Lote REFERENCES dbo.Lote(LoteId),
        Cantidad         DECIMAL(10,2) NOT NULL CONSTRAINT CK_CarritoDet_Cant CHECK (Cantidad > 0),
        FechaAgregado    DATETIME2 NOT NULL CONSTRAINT DF_CarritoDet_Fecha DEFAULT SYSDATETIME(),
        CONSTRAINT UQ_CarritoDet UNIQUE (CarritoId, LoteId)
    );
    CREATE INDEX IX_CarritoDet_Lote ON dbo.CarritoDetalle(LoteId);
END
GO


IF OBJECT_ID('dbo.PedidoEstadoHistorial', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.PedidoEstadoHistorial (
        HistorialId    INT IDENTITY(1,1) CONSTRAINT PK_PedidoHist PRIMARY KEY,
        PedidoId       INT NOT NULL CONSTRAINT FK_PedidoHist_Pedido REFERENCES dbo.Pedido(PedidoId),
        EstadoAnterior NVARCHAR(20) NULL,
        EstadoNuevo    NVARCHAR(20) NOT NULL,
        Motivo         NVARCHAR(200) NULL,
        UsuarioId      INT NULL CONSTRAINT FK_PedidoHist_Usuario REFERENCES dbo.Usuario(UsuarioId),
        Fecha          DATETIME2 NOT NULL CONSTRAINT DF_PedidoHist_Fecha DEFAULT SYSDATETIME()
    );
    CREATE INDEX IX_PedidoHist_Pedido ON dbo.PedidoEstadoHistorial(PedidoId, Fecha);
END
GO
