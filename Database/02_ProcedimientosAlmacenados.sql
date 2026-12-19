
USE ChacraDirecta;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Usuario_ObtenerPorEmail
    @Email NVARCHAR(120)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.UsuarioId, u.RolId, r.Nombre AS Rol, u.Nombres, u.Apellidos,
           u.Email, u.PasswordHash, u.Activo
    FROM dbo.Usuario u
    INNER JOIN dbo.Rol r ON r.RolId = u.RolId
    WHERE u.Email = @Email;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Cliente_Registrar
    @Nombres      NVARCHAR(80),
    @Apellidos    NVARCHAR(80),
    @Email        NVARCHAR(120),
    @PasswordHash NVARCHAR(200),
    @Telefono     NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF EXISTS (SELECT 1 FROM dbo.Usuario WHERE Email = @Email)
        THROW 50001, 'El correo ya está registrado.', 1;

    DECLARE @RolId INT = (SELECT RolId FROM dbo.Rol WHERE Nombre = 'Cliente');

    INSERT INTO dbo.Usuario (RolId, Nombres, Apellidos, Email, PasswordHash, Telefono)
    VALUES (@RolId, @Nombres, @Apellidos, @Email, @PasswordHash, @Telefono);

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS UsuarioId;
END
GO
