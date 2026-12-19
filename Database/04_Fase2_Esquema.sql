
USE ChacraDirecta;
GO


IF COL_LENGTH('dbo.Producto', 'ImagenUrl') IS NULL
    ALTER TABLE dbo.Producto ADD ImagenUrl NVARCHAR(300) NULL;
GO


IF OBJECT_ID('dbo.ProductorZona', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProductorZona (
        ProductorId INT NOT NULL CONSTRAINT FK_ProductorZona_Productor REFERENCES dbo.Productor(ProductorId),
        ZonaId      INT NOT NULL CONSTRAINT FK_ProductorZona_Zona REFERENCES dbo.ZonaEntrega(ZonaId),
        CONSTRAINT PK_ProductorZona PRIMARY KEY (ProductorId, ZonaId)
    );
    CREATE INDEX IX_ProductorZona_Zona ON dbo.ProductorZona(ZonaId);
END
GO


IF OBJECT_ID('dbo.LoteMovimiento', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.LoteMovimiento (
        MovimientoId    INT IDENTITY(1,1) CONSTRAINT PK_LoteMovimiento PRIMARY KEY,
        LoteId          INT NOT NULL CONSTRAINT FK_Mov_Lote REFERENCES dbo.Lote(LoteId),
        Tipo            NVARCHAR(15) NOT NULL
                        CONSTRAINT CK_Mov_Tipo CHECK (Tipo IN ('Ingreso','Merma','Ajuste','Venta','Anulacion')),
        Cantidad        DECIMAL(10,2) NOT NULL,          
        StockResultante DECIMAL(10,2) NOT NULL,
        Motivo          NVARCHAR(200) NULL,
        UsuarioId       INT NULL CONSTRAINT FK_Mov_Usuario REFERENCES dbo.Usuario(UsuarioId),
        Fecha           DATETIME2 NOT NULL CONSTRAINT DF_Mov_Fecha DEFAULT SYSDATETIME()
    );
    CREATE INDEX IX_Mov_Lote ON dbo.LoteMovimiento(LoteId, Fecha DESC);
END
GO


INSERT dbo.LoteMovimiento (LoteId, Tipo, Cantidad, StockResultante, Motivo)
SELECT l.LoteId, 'Ingreso', l.StockInicial, l.StockInicial, N'Registro inicial del lote'
FROM dbo.Lote l
WHERE NOT EXISTS (SELECT 1 FROM dbo.LoteMovimiento m WHERE m.LoteId = l.LoteId);
GO
