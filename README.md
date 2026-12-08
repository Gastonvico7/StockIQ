# StockIQ

Sistema de gestión de inventario para comercios de electrónica y electrodomésticos, con alertas de stock crítico y predicción de demanda.

Proyecto de la Práctica Profesional Supervisada (PPS) de la Tecnicatura Universitaria en Programación, UTN Facultad Regional Tucumán.

## Qué resuelve

Un comercio con varios canales de venta necesita saber qué le queda en stock, qué se está por agotar y cuánto va a vender. StockIQ junta esa información en un solo lugar y avisa antes de quedarse sin mercadería.

## Funcionalidades

- **Dashboard** con indicadores clave: ventas del mes, ticket promedio, stock crítico, valor del inventario, ventas de los últimos 30 días y por canal, y los productos que se agotan en menos de 7 días.
- **Productos** con stock mínimo (crítico) configurable. El producto que llega al mínimo se marca en rojo y suma al contador del menú.
- **Importación de productos desde Excel**: se descarga una plantilla, se completa y se sube. El sistema valida fila por fila, omite los códigos que ya existen e informa qué filas tienen errores y por qué. El stock inicial queda registrado en el historial.
- **Categorías** con garantía en meses. No se eliminan: se desactivan, y no se puede desactivar una categoría con productos activos.
- **Ventas** con descuento automático de stock, anulación con reposición y canal de venta (Mostrador, Tienda Nube, Empretienda, MercadoLibre). Abre mostrando las ventas activas de hoy; las anuladas y los días anteriores se piden con los filtros.
- **Movimientos de stock**: ingreso de mercadería, ajustes de inventario con motivo obligatorio e historial completo (ventas, anulaciones, ingresos y ajustes), con el usuario responsable y la fecha de cada movimiento.
- **Predicción de demanda** por producto y por mes, con ML.NET sobre el historial de ventas, y alerta de riesgo de quiebre. Los resultados se guardan en memoria para que la pantalla responda rápido.
- **Reportes en Excel** (solo Admin): el usuario elige qué exportar (categoría, nivel de stock, período, estado, canal) y ve cuántos registros se van a descargar. El archivo incluye totales y una hoja de detalle.
- **Usuarios y roles** (Admin y Empleado), con datos personales mínimos (nombre, apellido, DNI, teléfono, domicilio y correo), validados mientras se escriben y editables.
- **Recuperación de contraseña** por correo electrónico, con token de un solo uso.
- **Hora argentina**: las fechas se guardan en UTC y se muestran, filtran y exportan en hora de Argentina (UTC-3), de modo que "hoy" y los cortes de mes coinciden con el día real del comercio.
- **Información relevante siempre a la vista**: cada pantalla abre con tarjetas de resumen y lo crítico primero.

## Tecnologías

| Capa | Tecnología |
|---|---|
| Frontend | Blazor WebAssembly (.NET 8) |
| Backend | ASP.NET Core Web API (.NET 8) |
| Arquitectura | Clean Architecture, CQRS con MediatR |
| Base de datos | SQL Server con Entity Framework Core |
| Seguridad | ASP.NET Core Identity, JWT, roles |
| Machine learning | ML.NET |
| Excel | ClosedXML |
| Correo | MailKit (SMTP) |

## Estructura de la solución

```
StockIQ.Domain          Entidades del negocio
StockIQ.Application     Casos de uso (comandos, consultas y handlers)
StockIQ.Infrastructure  Acceso a datos, migraciones, servicios externos
StockIQ.API             Controladores y configuración de la API
StockIQ.Web             Aplicación Blazor WebAssembly
```

## Cómo ejecutarlo

### Requisitos

- .NET 8 SDK
- SQL Server (LocalDB o una instancia local)
- Visual Studio 2022 (recomendado)

### Pasos

1. Clonar el repositorio:
   ```
   git clone https://github.com/Gastonvico7/StockIQ.git
   ```
2. Configurar `StockIQ.API/appsettings.json`:
   - `ConnectionStrings:DefaultConnection`: cadena de conexión a tu SQL Server.
   - `JwtSettings:SecretKey`: una clave larga y propia (mínimo 32 caracteres).
   - `Email:Usuario` y `Email:Clave`: cuenta de Gmail y su **contraseña de aplicación** (solo para la recuperación de contraseña).
   - `FrontendUrl`: dirección donde corre la web.
3. Crear la base de datos aplicando las migraciones (en la Consola del Administrador de paquetes, con **Infrastructure** como proyecto predeterminado):
   ```
   Update-Database
   ```
4. En Visual Studio, configurar **varios proyectos de inicio** (`StockIQ.API` y `StockIQ.Web`) y ejecutar.

### Datos de demostración

Desde **Reportes** (con usuario Admin) se pueden cargar dos años de ventas simuladas para probar el dashboard y la predicción, y borrarlas cuando se quiera.

## Capturas

<!-- Agregá acá tus capturas: ![Dashboard](docs/dashboard.png) -->

## Seguridad y datos personales

- Las contraseñas se guardan solo como hash y deben cumplir una política de complejidad.
- **Bloqueo de cuenta**: después de 5 intentos fallidos de inicio de sesión la cuenta se bloquea 10 minutos; un ingreso correcto reinicia el contador.
- Los permisos se validan en la API, no solo en la pantalla: un Empleado no accede a Reportes ni a Usuarios.
- Cada movimiento de stock queda registrado con el usuario responsable, tomado de la sesión y no de lo que envíe el cliente.
- Los datos personales de los usuarios se piden con criterio de minimización, según la Ley 25.326 de Protección de Datos Personales.
- `appsettings.json` del repositorio **no contiene credenciales reales**.

## Autor

**Gastón Carrizo** — Tecnicatura Universitaria en Programación, UTN-FRT.
