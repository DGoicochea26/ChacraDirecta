# ChacraDirecta

### Plataforma web de comercialización y gestión de productos agrícolas

ChacraDirecta es una aplicación web desarrollada para conectar a productores agrícolas con clientes, facilitando la comercialización de productos, la administración de pedidos y la gestión de pagos mediante comprobantes.

La plataforma centraliza las operaciones comerciales en un entorno digital, con acceso diferenciado según el tipo de usuario y mecanismos de seguridad para proteger la información y las transacciones.

---

## Tecnologías utilizadas

| Tecnología | Descripción |
|---|---|
| C# | Lenguaje de programación principal |
| .NET 8 | Plataforma de desarrollo |
| ASP.NET Core MVC | Framework para la aplicación web |
| SQL Server | Sistema de gestión de base de datos |
| Dapper | Acceso y consulta de datos |
| Bootstrap 5 | Diseño de interfaces |
| jQuery | Interacciones de interfaz |
| AJAX | Comunicación asíncrona |
| JSON | Intercambio de información |

## Funcionalidades del sistema

### 1. Gestión de usuarios y acceso

- Inicio y cierre de sesión.
- Control de acceso según roles.
- Protección de las funcionalidades según los permisos de cada usuario.
- Gestión de sesiones y autenticación.

### 2. Gestión de productores

- Administración de información de productores.
- Acceso a las funcionalidades correspondientes al rol de productor.
- Gestión de las operaciones relacionadas con sus productos.

### 3. Catálogo de productos

- Consulta de productos agrícolas.
- Organización de productos por categorías.
- Visualización de información de los productos disponibles.
- Gestión de información comercial.

### 4. Gestión de pedidos

- Registro y consulta de pedidos.
- Asociación de pedidos con sus respectivos clientes.
- Consulta de importes y estados.
- Seguimiento de las operaciones comerciales.

### 5. Carrito de compras

- Incorporación de productos al carrito.
- Consulta de productos seleccionados.
- Gestión de cantidades e importes.
- Preparación de pedidos para su registro.

### 6. Gestión de pagos

El sistema incorpora un proceso de pago mediante comprobantes, permitiendo que el cliente registre el pago de sus pedidos y que el administrador realice la validación correspondiente.

**Funciones del cliente:**
- Consultar sus pedidos con importes pendientes.
- Acceder a la sección Mis pagos.
- Enviar comprobantes en formato PDF, JPG o PNG.
- Consultar el estado de sus pagos.
- Revisar el historial de envíos.
- Consultar los motivos de rechazo.
- Reenviar comprobantes rechazados.

**Funciones del administrador:**
- Consultar los pagos registrados.
- Filtrar pagos por estado, fechas, cliente, pedido u operación.
- Visualizar y descargar comprobantes.
- Iniciar la revisión de pagos.
- Aprobar comprobantes.
- Rechazar comprobantes indicando el motivo.
- Consultar el historial de revisiones.

### 7. Gestión de comprobantes

El sistema permite almacenar y consultar comprobantes de pago de manera controlada.

- Formatos permitidos: PDF, JPG y PNG.
- Tamaño máximo: 5 MB.
- Validación de extensión, tamaño y firma del contenido.
- Generación de nombres únicos mediante GUID.
- Almacenamiento fuera del directorio público `wwwroot`.
- Control de acceso para el cliente propietario y el administrador.

La ubicación predeterminada de los archivos es:

`ChacraDirecta.Web/App_Data/comprobantes`

La ruta se puede configurar mediante `Pagos:CarpetaComprobantes`.

Los archivos se almacenan físicamente y la base de datos conserva sus referencias.

---

## Roles de usuario

El sistema contempla tres roles principales:

| Rol | Responsabilidades |
|---|---|
| Administrador | Administración general y supervisión de pagos. |
| Productor | Gestión de las operaciones correspondientes a sus productos. |
| Cliente | Consulta de productos, realización de pedidos y gestión de pagos. |

Cada rol dispone de permisos específicos para garantizar que las operaciones se realicen de acuerdo con sus responsabilidades.

## Flujo de pagos

El proceso de pago sigue el siguiente flujo:

1. El cliente selecciona un pedido pendiente de pago.
2. El sistema calcula el importe correspondiente en el servidor.
3. El cliente registra los datos de la operación y adjunta su comprobante.
4. El pago queda registrado para revisión administrativa.
5. El administrador inicia la revisión del comprobante.
6. El administrador aprueba o rechaza el pago.
7. El cliente puede consultar el resultado de la revisión.

**Estados del pago:**

- Pendiente de pago.
- Comprobante enviado.
- En revisión.
- Pago aprobado.
- Pago rechazado.

Un pedido se considera pagado únicamente después de la aprobación administrativa.

## Seguridad del sistema

ChacraDirecta incorpora controles para proteger la información y las operaciones:

- Validación de permisos según el rol del usuario.
- Identificación del cliente mediante la sesión autenticada.
- Cálculo del importe en el servidor.
- Restricción de acceso a comprobantes de otros usuarios.
- Autorización administrativa para modificar estados de pago.
- Validaciones adicionales en los procedimientos almacenados.
- Prevención de reutilización de números de operación.
- Identificación de archivos mediante hash SHA-256.
- Verificación de que el importe continúe vigente antes de aprobar un pago.
- Validación del contenido real de los archivos adjuntos.

## Arquitectura y organización

La aplicación utiliza el patrón Modelo-Vista-Controlador (MVC) de ASP.NET Core.

Esta organización permite separar las responsabilidades de la aplicación:

- **Modelos:** representan las entidades y estructuras de información.
- **Vistas:** presentan las interfaces con las que interactúan los usuarios.
- **Controladores:** reciben solicitudes y coordinan las operaciones.
- **Servicios:** concentran las reglas y la lógica de negocio.
- **Acceso a datos:** permite interactuar con SQL Server mediante Dapper.
- **Base de datos:** almacena la información de usuarios, productos, pedidos y pagos.

## Ejecución del proyecto

### Requisitos

- .NET 8 SDK.
- SQL Server.
- Visual Studio o Visual Studio Code.

### Restauración y compilación

Desde el directorio raíz de la solución:

```bash
dotnet restore
dotnet build
```

### Ejecución

```bash
cd ChacraDirecta.Web
dotnet run --launch-profile ChacraDirecta.Web
```

### Base de datos

La aplicación utiliza SQL Server para almacenar la información del sistema. La configuración de conexión se encuentra en los archivos de configuración de la aplicación.

Los scripts SQL del proyecto se encuentran organizados dentro del directorio `Database`.

## Documentación

El proyecto cuenta con documentación académica y técnica que describe el análisis, diseño, arquitectura y funcionamiento de la plataforma.

La documentación y los diagramas se encuentran organizados como recursos complementarios al código fuente.

---

## ChacraDirecta

**Conectando productores agrícolas con clientes mediante una plataforma digital.**
