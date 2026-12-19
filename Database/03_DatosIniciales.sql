
USE ChacraDirecta;
GO
INSERT dbo.Rol (Nombre) VALUES ('Administrador'),('Productor'),('Cliente');

DECLARE @Adm INT=(SELECT RolId FROM dbo.Rol WHERE Nombre='Administrador'),
        @Pro INT=(SELECT RolId FROM dbo.Rol WHERE Nombre='Productor'),
        @Cli INT=(SELECT RolId FROM dbo.Rol WHERE Nombre='Cliente');

INSERT dbo.Usuario (RolId,Nombres,Apellidos,Email,PasswordHash,Telefono) VALUES
 (@Adm,'Carlos','Quispe','admin@chacradirecta.pe','100000.AL7WGFSnJK6qYlAaRUSrog==.1L+h/0BRawSsLSV0Lxp/IH4lRnhY3MUBR65U6R+avZc=','999111222'),
 (@Pro,'María','Huamán','maria@chacradirecta.pe','100000.DfSlxxKjhNitlN2kn6ismw==.3UjwN2FNfYXUVSpSeuxXWZzyJio2S8k7BW7sSmqYq4Q=','999333444'),
 (@Pro,'Luis','Rojas','luis@chacradirecta.pe','100000.Dla3GKWG5P2F1sNA7G9Q1w==.puaGFD4SZG++q5k6B5aQs3aGTGg0WF3kMiOI0yYfXuM=','999555666'),
 (@Cli,'Ana','Torres','ana@correo.pe','100000.FbNQPIhCI3kutfLDfNRQ8w==.h4hasFrNooCzJzjrG+uoumqCEVjmXeUD0sXEkQjjSy4=','999777888');

INSERT dbo.Productor (UsuarioId,NombreChacra,Ubicacion,Descripcion) VALUES
 ((SELECT UsuarioId FROM dbo.Usuario WHERE Email='maria@chacradirecta.pe'),'Chacra Santa Rosa','Huaral, Lima','Hortalizas de temporada sin agroquímicos.'),
 ((SELECT UsuarioId FROM dbo.Usuario WHERE Email='luis@chacradirecta.pe'),'Frutales del Valle','Cañete, Lima','Frutas y tubérculos de la zona de Cañete.');

INSERT dbo.Categoria (Nombre) VALUES ('Verduras'),('Frutas'),('Tubérculos y raíces'),('Hierbas y aromáticas');

INSERT dbo.ZonaEntrega (Nombre,CostoEnvio) VALUES
 ('Lima Centro',6.00),('Miraflores / San Isidro',8.00),('Santiago de Surco',8.00),('Los Olivos',10.00);

DECLARE @P1 INT=(SELECT ProductorId FROM dbo.Productor WHERE NombreChacra='Chacra Santa Rosa'),
        @P2 INT=(SELECT ProductorId FROM dbo.Productor WHERE NombreChacra='Frutales del Valle'),
        @Ver INT=(SELECT CategoriaId FROM dbo.Categoria WHERE Nombre='Verduras'),
        @Fru INT=(SELECT CategoriaId FROM dbo.Categoria WHERE Nombre='Frutas'),
        @Tub INT=(SELECT CategoriaId FROM dbo.Categoria WHERE Nombre='Tubérculos y raíces'),
        @Hie INT=(SELECT CategoriaId FROM dbo.Categoria WHERE Nombre='Hierbas y aromáticas');

INSERT dbo.Producto (ProductorId,CategoriaId,Nombre,UnidadMedida,Descripcion) VALUES
 (@P1,@Ver,'Lechuga crespa','unidad','Lechuga fresca cosechada al día.'),
 (@P1,@Ver,'Tomate italiano','kg','Tomate para ensalada y salsas.'),
 (@P1,@Hie,'Culantro','atado','Atado grande de culantro.'),
 (@P2,@Fru,'Mandarina','kg','Mandarina dulce de temporada.'),
 (@P2,@Fru,'Palta Fuerte','kg','Palta cremosa de cosecha reciente.'),
 (@P2,@Tub,'Camote amarillo','kg','Camote amarillo de pulpa suave.');

INSERT dbo.Lote (ProductoId,FechaCosecha,FechaVencimiento,PrecioUnitario,StockInicial,StockActual)
SELECT ProductoId, CAST(GETDATE() AS DATE), DATEADD(DAY, v.Dias, CAST(GETDATE() AS DATE)), v.Precio, v.Stock, v.Stock
FROM dbo.Producto p
JOIN (VALUES ('Lechuga crespa',4,2.50,60),('Tomate italiano',6,4.20,80),('Culantro',3,1.50,100),
             ('Mandarina',10,3.80,120),('Palta Fuerte',7,9.50,50),('Camote amarillo',20,3.00,90)) v(Nombre,Dias,Precio,Stock)
  ON v.Nombre = p.Nombre;
GO
