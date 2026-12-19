
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO
USE ChacraDirecta;
GO


IF COL_LENGTH('dbo.Compra', 'EstadoPago') IS NULL
    ALTER TABLE dbo.Compra ADD EstadoPago NVARCHAR(12) NOT NULL CONSTRAINT DF_Compra_EstadoPago DEFAULT 'Pendiente';
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Compra_EstadoPago')
    ALTER TABLE dbo.Compra ADD CONSTRAINT CK_Compra_EstadoPago
        CHECK (EstadoPago IN ('Pendiente','Enviado','EnRevision','Aprobado','Rechazado'));
GO


IF OBJECT_ID('dbo.Pago', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Pago (
        PagoId             INT IDENTITY(1,1) CONSTRAINT PK_Pago PRIMARY KEY,
        CompraId           INT NOT NULL CONSTRAINT FK_Pago_Compra REFERENCES dbo.Compra(CompraId),
        Importe            DECIMAL(10,2) NOT NULL CONSTRAINT CK_Pago_Importe CHECK (Importe > 0),
        MetodoPago         NVARCHAR(20) NOT NULL CONSTRAINT CK_Pago_Metodo CHECK (MetodoPago IN ('Transferencia','Yape','Plin','Deposito')),
        NumeroOperacion    NVARCHAR(40) NOT NULL,
        FechaPago          DATE NOT NULL,
        Estado             NVARCHAR(12) NOT NULL CONSTRAINT CK_Pago_Estado CHECK (Estado IN ('Enviado','EnRevision','Aprobado','Rechazado')),
        MotivoRechazo      NVARCHAR(200) NULL,
        RevisadoPor        INT NULL CONSTRAINT FK_Pago_Revisor REFERENCES dbo.Usuario(UsuarioId),
        FechaRevision      DATETIME2 NULL,
        FechaRegistro      DATETIME2 NOT NULL CONSTRAINT DF_Pago_Registro DEFAULT SYSDATETIME(),
        FechaActualizacion DATETIME2 NOT NULL CONSTRAINT DF_Pago_Act DEFAULT SYSDATETIME()
    );
    
    CREATE UNIQUE INDEX UX_Pago_Vigente ON dbo.Pago(CompraId) WHERE Estado <> 'Rechazado';
    CREATE INDEX IX_Pago_Estado ON dbo.Pago(Estado, FechaRegistro DESC);
    CREATE INDEX IX_Pago_Operacion ON dbo.Pago(MetodoPago, NumeroOperacion);
END
GO

IF OBJECT_ID('dbo.PagoComprobante', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.PagoComprobante (
        ComprobanteId  INT IDENTITY(1,1) CONSTRAINT PK_PagoComprobante PRIMARY KEY,
        PagoId         INT NOT NULL CONSTRAINT UQ_Comprobante_Pago UNIQUE
                       CONSTRAINT FK_Comprobante_Pago REFERENCES dbo.Pago(PagoId),
        NombreOriginal NVARCHAR(200) NOT NULL,
        NombreArchivo  NVARCHAR(80) NOT NULL,      
        ContentType    NVARCHAR(50) NOT NULL,
        Extension      NVARCHAR(5) NOT NULL CONSTRAINT CK_Comprobante_Ext CHECK (Extension IN ('.pdf','.jpg','.png')),
        TamanoBytes    INT NOT NULL CONSTRAINT CK_Comprobante_Tam CHECK (TamanoBytes > 0),
        HashSha256     CHAR(64) NOT NULL,
        FechaCarga     DATETIME2 NOT NULL CONSTRAINT DF_Comprobante_Fecha DEFAULT SYSDATETIME()
    );
    CREATE INDEX IX_Comprobante_Hash ON dbo.PagoComprobante(HashSha256);
END
GO

IF OBJECT_ID('dbo.PagoHistorial', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.PagoHistorial (
        HistorialId    INT IDENTITY(1,1) CONSTRAINT PK_PagoHistorial PRIMARY KEY,
        PagoId         INT NOT NULL CONSTRAINT FK_PagoHist_Pago REFERENCES dbo.Pago(PagoId),
        EstadoAnterior NVARCHAR(12) NULL,
        EstadoNuevo    NVARCHAR(12) NOT NULL,
        Motivo         NVARCHAR(200) NULL,
        UsuarioId      INT NOT NULL CONSTRAINT FK_PagoHist_Usuario REFERENCES dbo.Usuario(UsuarioId),
        Fecha          DATETIME2 NOT NULL CONSTRAINT DF_PagoHist_Fecha DEFAULT SYSDATETIME()
    );
    CREATE INDEX IX_PagoHist_Pago ON dbo.PagoHistorial(PagoId, Fecha);
END
GO
