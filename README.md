# User Management API — API REST de gestión de usuarios en ASP.NET Core

API REST construida con **ASP.NET Core 10** que expone endpoints CRUD para
administrar usuarios, con validación de datos, pipeline de middleware
(errores, logging y autenticación) y documentación OpenAPI/Swagger.

## Endpoints CRUD

| Método | Ruta | Descripción | Respuestas |
|---|---|---|---|
| `GET` | `/api/users` | Lista usuarios. Filtros: `?departamento=` y `?activo=` | `200` |
| `GET` | `/api/users/{id}` | Obtiene un usuario | `200`, `404` |
| `POST` | `/api/users` | Crea un usuario | `201`, `400`, `409` |
| `PUT` | `/api/users/{id}` | Actualiza un usuario | `200`, `400`, `404`, `409` |
| `DELETE` | `/api/users/{id}` | Elimina un usuario | `204`, `404` |
| `GET` | `/health` | Estado del servicio (público) | `200` |

Todas las rutas bajo `/api` exigen la cabecera `X-Api-Key`.

### Ejemplo

```bash
curl -X POST http://localhost:5210/api/users \
  -H "X-Api-Key: clave-de-desarrollo-cambiar-en-produccion" \
  -H "Content-Type: application/json" \
  -d '{"nombre":"Ana López","email":"ana@correo.com","departamento":"Ventas","fechaNacimiento":"1995-04-12"}'
```

## Validación

Solo se procesan datos de usuario válidos. Las reglas viven en
[`Models/UserDtos.cs`](UserManagementApi/Models/UserDtos.cs):

- **Nombre** obligatorio, entre 3 y 80 caracteres.
- **Email** obligatorio, con formato válido, máximo 120 caracteres.
- **Departamento** opcional, máximo 50 caracteres.
- **Fecha de nacimiento** obligatoria; no puede ser futura y el usuario debe ser
  mayor de 18 años (regla implementada con `IValidatableObject`, porque las
  anotaciones de datos no cubren cálculos de edad).
- **Email único**: crear o actualizar con un correo ya usado devuelve `409 Conflict`.
  Al actualizar se excluye al propio usuario, para que conservar su correo no
  cuente como duplicado.
- Los correos se normalizan a minúsculas y sin espacios antes de guardarse.

Los errores se devuelven como `ProblemDetails` con la lista de campos afectados:

```json
{
  "title": "Datos de usuario inválidos",
  "status": 400,
  "instance": "/api/users",
  "errors": {
    "Email": ["El correo electrónico no tiene un formato válido."],
    "Nombre": ["El nombre es obligatorio."]
  }
}
```

## Pipeline de middleware

Registrado en [`Program.cs`](UserManagementApi/Program.cs). **El orden importa:**

```
Petición
   ↓
1. ExceptionHandlingMiddleware   → captura cualquier excepción no controlada
   ↓
2. RequestLoggingMiddleware      → id de correlación + método, ruta, código y duración
   ↓
3. ApiKeyAuthenticationMiddleware → exige X-Api-Key en /api
   ↓
4. Controladores (UsersController)
```

- **[`ExceptionHandlingMiddleware`](UserManagementApi/Middleware/ExceptionHandlingMiddleware.cs)**
  va primero para envolver a todos los demás. Registra la excepción completa en el
  log pero devuelve al cliente un `ProblemDetails` genérico, sin trazas internas.
  Si la respuesta ya empezó a enviarse, relanza en vez de corromperla.
- **[`RequestLoggingMiddleware`](UserManagementApi/Middleware/RequestLoggingMiddleware.cs)**
  va *antes* de la autenticación a propósito: así los rechazos `401` también quedan
  registrados. Asigna un `X-Correlation-Id` (o respeta el que envíe el cliente) y lo
  propaga al scope de logging.
- **[`ApiKeyAuthenticationMiddleware`](UserManagementApi/Middleware/ApiKeyAuthenticationMiddleware.cs)**
  compara la clave con `CryptographicOperations.FixedTimeEquals` para no filtrarla
  por tiempos de respuesta. Deja públicas la raíz, `/health` y OpenAPI.

## OpenAPI y Swagger

- Documento OpenAPI generado con `Microsoft.AspNetCore.OpenApi`: **`/openapi/v1.json`**
- Interfaz Swagger UI: **`/swagger`**

Ambos se exponen solo en el entorno de desarrollo. Los atributos
`[ProducesResponseType]` del controlador hacen que el documento declare cada
código de respuesta posible por endpoint.

## Ejecutar

```bash
dotnet run --project UserManagementApi
# API:     http://localhost:5210
# Swagger: http://localhost:5210/swagger
```

La clave de API se lee de la configuración (`ApiKey`). En producción debe
establecerse por variable de entorno o gestor de secretos, nunca en `appsettings.json`.

## Pruebas

```bash
dotnet test
```

**31 pruebas de integración** que levantan la API completa en memoria con
`WebApplicationFactory`, de modo que ejercitan el pipeline de middleware real y no
solo las clases sueltas:

- [`CrudEndpointTests.cs`](UserManagementApi.Tests/CrudEndpointTests.cs) — los cuatro
  verbos, cabecera `Location` en el `201`, filtros de la lista, `404` en id inexistente
  para GET/PUT/DELETE y conservación de `CreadoEn` al actualizar.
- [`ValidationTests.cs`](UserManagementApi.Tests/ValidationTests.cs) — cada regla por
  separado, límite exacto de 80 caracteres, correo duplicado, menor de edad, fecha
  futura, formato `ProblemDetails` y JSON malformado.
- [`MiddlewareTests.cs`](UserManagementApi.Tests/MiddlewareTests.cs) — rechazo sin clave
  y con clave incorrecta, acceso con clave válida, `/health` público, generación y
  propagación del id de correlación.

## Depuración y optimización asistida por IA

| Problema | Cómo se detectó y resolvió |
|---|---|
| Colisión de sobrecarga | El método auxiliar `Problem(...)` chocaba con `ControllerBase.Problem(...)`, que tiene una firma casi idéntica con parámetros opcionales. Se renombró a `BuildProblem` antes de que provocara una resolución silenciosamente incorrecta. |
| Prueba mal construida | La prueba de "nombre demasiado largo" **falló al ejecutarse**: la cadena tenía 79 caracteres, justo debajo del límite de 80, así que la API devolvía `201`. Se reemplazó por una prueba que comprueba el límite exacto (80 válido / 81 inválido). |
| Vulnerabilidad de dependencia | El build avisó de `NU1903` en `Microsoft.OpenApi` 2.0.0 (severidad alta, GHSA-v5pm-xwqc-g5wc), traído transitivamente. Se fijó la versión 2.11.0. El build pasó de 4 advertencias a 0. |
| Orden del pipeline | El logging estaba después de la autenticación, lo que dejaba los `401` sin registrar. Se movió antes, y hay una prueba que lo bloquea (`Las_peticiones_rechazadas_tambien_reciben_id_de_correlacion`). |
| Cabecera perdida | El `X-Correlation-Id` no llegaba en respuestas escritas por middleware posterior. Se añadió `Response.OnStarting` para fijarla justo antes de enviar. |
| Duplicado falso en PUT | La comprobación de correo único marcaba conflicto cuando un usuario conservaba su propio correo. Se añadió el parámetro `excluyendoId`. |
| Concurrencia | El repositorio se registra como *singleton*, así que las peticiones simultáneas comparten estado. Se protegió con `Lock` en todas las operaciones. |
| Dependencias sobrantes | Se eliminaron `WeatherForecast.cs` y su controlador de la plantilla. Para Swagger se añadió solo `Swashbuckle.AspNetCore.SwaggerUI` (la interfaz) en vez del paquete completo, ya que el documento OpenAPI lo genera `Microsoft.AspNetCore.OpenApi`. |
