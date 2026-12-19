
IF DB_ID('ChacraDirecta') IS NULL CREATE DATABASE ChacraDirecta;
GO
USE ChacraDirecta;
GO

CREATE TABLE dbo.Rol (
    RolId  INT IDENTITY(1,1) CONSTRAINT PK_Rol PRIMARY KEY,
    Nombre NVARCHAR(30) NOT NULL CONSTRAINT UQ_Rol_Nombre UNIQUE
);

CREATE TABLE dbo.Usuario (
    UsuarioId     INT IDENTITY(1,1) CONSTRAINT PK_Usuario PRIMARY KEY,
    RolId         INT NOT NULL CONSTRAINT FK_Usuario_Rol REFERENCES dbo.Rol(RolId),
    Nombres       NVARCHAR(80)  NOT NULL,
    Apellidos     NVARCHAR(80)  NOT NULL,
    Email         NVARCHAR(120) NOT NULL CONSTRAINT UQ_Usuario_Email UNIQUE,
    PasswordHash  NVARCHAR(200) NOT NULL,
    Telefono      NVARCHAR(20)  NULL,
    Activo        BIT NOT NULL CONSTRAINT DF_Usuario_Activo DEFAULT 1,
    FechaRegistro DATETIME2 NOT NULL CONSTRAINT DF_Usuario_Fecha DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.Productor (
    ProductorId INT IDENTITY(1,1) CONSTRAINT PK_Productor PRIMARY KEY,
    UsuarioId   INT NOT NULL CONSTRAINT UQ_Productor_Usuario UNIQUE
                CONSTRAINT FK_Productor_Usuario REFERENCES dbo.Usuario(UsuarioId),
    NombreChacra NVARCHAR(100) NOT NULL,
    Ubicacion    NVARCHAR(120) NOT NULL,
    Descripcion  NVARCHAR(300) NULL,
    Activo       BIT NOT NULL CONSTRAINT DF_Productor_Activo DEFAULT 1
);

CREATE TABLE dbo.Categoria (
    CategoriaId INT IDENTITY(1,1) CONSTRAINT PK_Categoria PRIMARY KEY,
    Nombre      NVARCHAR(60) NOT NULL CONSTRAINT UQ_Categoria_Nombre UNIQUE,
    Activo      BIT NOT NULL CONSTRAINT DF_Categoria_Activo DEFAULT 1
);

CREATE TABLE dbo.Producto (
    ProductoId   INT IDENTITY(1,1) CONSTRAINT PK_Producto PRIMARY KEY,
    ProductorId  INT NOT NULL CONSTRAINT FK_Producto_Productor REFERENCES dbo.Productor(ProductorId),
    CategoriaId  INT NOT NULL CONSTRAINT FK_Producto_Categoria REFERENCES dbo.Categoria(CategoriaId),
    Nombre       NVARCHAR(100) NOT NULL,
    UnidadMedida NVARCHAR(15)  NOT NULL,
    Descripcion  NVARCHAR(300) NULL,
    Activo       BIT NOT NULL CONSTRAINT DF_Producto_Activo DEFAULT 1,
    CONSTRAINT UQ_Producto_Productor_Nombre UNIQUE (ProductorId, Nombre)
);

CREATE TABLE dbo.Lote (
    LoteId           INT IDENTITY(1,1) CONSTRAINT PK_Lote PRIMARY KEY,
    ProductoId       INT NOT NULL CONSTRAINT FK_Lote_Producto REFERENCES dbo.Producto(ProductoId),
    FechaCosecha     DATE NOT NULL,
    FechaVencimiento DATE NOT NULL,
    PrecioUnitario   DECIMAL(10,2) NOT NULL CONSTRAINT CK_Lote_Precio CHECK (PrecioUnitario > 0),
    StockInicial     DECIMAL(10,2) NOT NULL CONSTRAINT CK_Lote_StockIni CHECK (StockInicial >= 0),
    StockActual      DECIMAL(10,2) NOT NULL CONSTRAINT CK_Lote_StockAct CHECK (StockActual >= 0),
    Activo           BIT NOT NULL CONSTRAINT DF_Lote_Activo DEFAULT 1,
    CONSTRAINT CK_Lote_Fechas CHECK (FechaVencimiento >= FechaCosecha),
    CONSTRAINT CK_Lote_Stock  CHECK (StockActual <= StockInicial)
);

CREATE TABLE dbo.ZonaEntrega (
    ZonaId     INT IDENTITY(1,1) CONSTRAINT PK_ZonaEntrega PRIMARY KEY,
    Nombre     NVARCHAR(60) NOT NULL CONSTRAINT UQ_Zona_Nombre UNIQUE,
    CostoEnvio DECIMAL(8,2) NOT NULL CONSTRAINT CK_Zona_Costo CHECK (CostoEnvio >= 0),
    Activo     BIT NOT NULL CONSTRAINT DF_Zona_Activo DEFAULT 1
);

CREATE TABLE dbo.Compra (
    CompraId         INT IDENTITY(1,1) CONSTRAINT PK_Compra PRIMARY KEY,
    ClienteId        INT NOT NULL CONSTRAINT FK_Compra_Cliente REFERENCES dbo.Usuario(UsuarioId),
    ZonaId           INT NOT NULL CONSTRAINT FK_Compra_Zona REFERENCES dbo.ZonaEntrega(ZonaId),
    DireccionEntrega NVARCHAR(200) NOT NULL,
    FechaEntrega     DATE NOT NULL,
    Subtotal         DECIMAL(10,2) NOT NULL,
    CostoEnvio       DECIMAL(8,2)  NOT NULL,
    Total            DECIMAL(10,2) NOT NULL,
    FechaCompra      DATETIME2 NOT NULL CONSTRAINT DF_Compra_Fecha DEFAULT SYSUTCDATETIME(),
    Estado           NVARCHAR(20) NOT NULL CONSTRAINT DF_Compra_Estado DEFAULT 'Confirmada'
                     CONSTRAINT CK_Compra_Estado CHECK (Estado IN ('Confirmada','Cancelada','Entregada'))
);

CREATE TABLE dbo.Pedido (
    PedidoId    INT IDENTITY(1,1) CONSTRAINT PK_Pedido PRIMARY KEY,
    CompraId    INT NOT NULL CONSTRAINT FK_Pedido_Compra REFERENCES dbo.Compra(CompraId),
    ProductorId INT NOT NULL CONSTRAINT FK_Pedido_Productor REFERENCES dbo.Productor(ProductorId),
    Subtotal    DECIMAL(10,2) NOT NULL,
    Estado      NVARCHAR(20) NOT NULL CONSTRAINT DF_Pedido_Estado DEFAULT 'Pendiente'
                CONSTRAINT CK_Pedido_Estado CHECK (Estado IN ('Pendiente','Preparado','Entregado','Cancelado'))
);

CREATE TABLE dbo.PedidoDetalle (
    DetalleId      INT IDENTITY(1,1) CONSTRAINT PK_PedidoDetalle PRIMARY KEY,
    PedidoId       INT NOT NULL CONSTRAINT FK_Detalle_Pedido REFERENCES dbo.Pedido(PedidoId),
    LoteId         INT NOT NULL CONSTRAINT FK_Detalle_Lote REFERENCES dbo.Lote(LoteId),
    Cantidad       DECIMAL(10,2) NOT NULL CONSTRAINT CK_Detalle_Cant CHECK (Cantidad > 0),
    PrecioUnitario DECIMAL(10,2) NOT NULL,
    Importe AS (Cantidad * PrecioUnitario) PERSISTED
);

CREATE INDEX IX_Usuario_Rol        ON dbo.Usuario(RolId);
CREATE INDEX IX_Producto_Productor ON dbo.Producto(ProductorId);
CREATE INDEX IX_Producto_Categoria ON dbo.Producto(CategoriaId);
CREATE INDEX IX_Lote_Producto      ON dbo.Lote(ProductoId) INCLUDE (FechaVencimiento, StockActual, PrecioUnitario);
CREATE INDEX IX_Compra_Cliente     ON dbo.Compra(ClienteId, FechaCompra);
CREATE INDEX IX_Pedido_Compra      ON dbo.Pedido(CompraId);
CREATE INDEX IX_Pedido_Productor   ON dbo.Pedido(ProductorId, Estado);
CREATE INDEX IX_Detalle_Pedido     ON dbo.PedidoDetalle(PedidoId);
CREATE INDEX IX_Detalle_Lote       ON dbo.PedidoDetalle(LoteId);
GO
