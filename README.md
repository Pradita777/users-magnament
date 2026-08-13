# User API — Prueba técnica C# / Summit Systems

[![Docker Hub](https://img.shields.io/badge/Docker%20Hub-pradita777%2Fusers-2496ED?logo=docker&logoColor=white)](https://hub.docker.com/r/pradita777/users)
[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Tests](https://img.shields.io/badge/tests-121%20passing-brightgreen)](#pruebas)

API REST en **.NET 10** que genera usuarios a partir de [randomuser.me](https://randomuser.me/api/),
los persiste con la contraseña hasheada y permite consultarlos y validar sus credenciales.

La persistencia es intercambiable sin recompilar: **memoria** o **un archivo JSON por usuario**.

## 🚀 Demo en vivo

La API está desplegada en una VM de Azure:

| | |
|---|---|
| **Swagger UI** | **http://20.246.43.9:8080/swagger/index.html** |
| API | http://20.246.43.9:8080/api/v1/users/GetUsers |
| OpenAPI | http://20.246.43.9:8080/openapi/v1.json |
| Imagen Docker | [`pradita777/users`](https://hub.docker.com/r/pradita777/users) |

Corre en Docker con `FileDatabase`, así que los usuarios que crees **persisten
entre reinicios**. Pruébala desde Swagger en este orden:
`GenerateUser` → copia el JSON → `SaveUser` → `GetUsers` → `ValidateUser`.

> Sin autenticación y con Swagger abierto: es un entorno de demostración.

---

## Índice

- [Demo en vivo](#-demo-en-vivo)
- [Puesta en marcha](#puesta-en-marcha)
- [Endpoints](#endpoints)
- [Arquitectura](#arquitectura)
- [Persistencia intercambiable](#persistencia-intercambiable)
- [Seguridad de contraseñas](#seguridad-de-contraseñas)
- [Pruebas](#pruebas)
- [Docker y despliegue en VM](#docker-y-despliegue-en-vm)
- [Decisiones de diseño](#decisiones-de-diseño)
- [Limitaciones conocidas](#limitaciones-conocidas)

---

## Puesta en marcha

**Requisitos:** [.NET SDK 10](https://dotnet.microsoft.com/download) o Docker.

```bash
git clone <url-del-repo>
cd SummitApi
dotnet run --project src/User.Api.Core
```

| Recurso | URL |
|---|---|
| API | http://localhost:5113/api/v1/users |
| Swagger UI | http://localhost:5113/swagger |
| Documento OpenAPI | http://localhost:5113/openapi/v1.json |

El archivo [`src/User.Api.Core/User.Api.Core.http`](src/User.Api.Core/User.Api.Core.http)
trae 14 peticiones listas para ejecutar desde Visual Studio o VS Code, incluidos
los casos de error. Ejecuta primero la petición 1 (`GenerateUser`): las demás
reutilizan su respuesta encadenando variables.

---

## Endpoints

Base: `/api/v1/users`

### `POST /GenerateUser`

Consume randomuser.me, mapea el resultado y lo devuelve **sin guardarlo**.
La contraseña viaja en claro para que puedas pasarla a `SaveUser`.

```jsonc
// 200 OK
{
  "id": "c818d0da-9fde-4c12-a5cf-766fd02e3636",
  "firstName": "Wiktor",
  "lastName": "Lysgård",
  "email": "wiktor.lysgard@example.com",
  "username": "beautifulpanda667",
  "password": "buckley",
  "birthday": "1965-10-15T03:51:45.841-05:00"
}
```

| Código | Cuándo |
|---|---|
| `200` | Usuario generado |
| `502` | randomuser.me no respondió con resultados |

### `POST /SaveUser`

Persiste el usuario. **Hashea la contraseña** antes de guardar.

```jsonc
// 201 Created
// Location: /api/v1/users/GetUsers?username=bluedog225
{
  "id": "37886131-6563-430a-973d-f614fdc839f7",
  "firstName": "Ben",
  "lastName": "Stevens",
  "email": "ben.stevens@example.com",
  "username": "bluedog225",
  "birthday": "1956-12-07T22:34:33.062-05:00"
  // sin "password": la respuesta es un UserDto
}
```

| Código | Cuándo |
|---|---|
| `201` | Guardado, con cabecera `Location` |
| `400` | Body inválido, o username inutilizable como nombre de archivo |
| `409` | El username ya existe |

El 400 y el 409 se distinguen, y el mensaje dice el motivo real:

```jsonc
// 409 -> {"message":"Ya existe un usuario con el username 'bluedog225'."}
// 400 -> {"message":"El username '../../hackeado' contiene caracteres no válidos..."}
```

### `GET /GetUsers?username=`

Sin `username` devuelve **todos** los usuarios; con `username`, **ese** usuario
(o `{}` si no existe). La respuesta es un `UserDto`: **nunca incluye la contraseña**,
ni siquiera hasheada.

### `POST /ValidateUser`

```jsonc
// Request
{ "username": "beautifulpanda667", "password": "buckley" }
```

| Código | Cuándo |
|---|---|
| `200` | Credenciales válidas |
| `400` | Falta `username` o `password` |
| `403` | El usuario existe pero la contraseña no coincide |
| `404` | El usuario no existe |

---

## Arquitectura

```
src/User.Api.Core/
├── Controllers/
│   └── UsersController.cs      Traduce HTTP -> servicio. Cero lógica de negocio.
├── Servicios/                  Un "Business" por caso de uso, todos con Process()
│   ├── CreateUserBusiness.cs       consume randomuser.me y mapea
│   ├── SaveUserBusiness.cs         hashea y persiste
│   ├── GetUserBusiness.cs          consulta
│   ├── ValidateUserBusiness.cs     valida credenciales
│   ├── ServiceState.cs             Acepted | Rejected
│   └── ValidationState.cs          NotFound | InvalidPassword | Valid
├── Db/
│   ├── DataBase.cs             Clase base + singleton Instance + UseProvider
│   ├── DatabaseExceptions.cs   DuplicateUsername (409) / InvalidUsername (400)
│   ├── MemoryDatabase.cs       Lista estática en memoria
│   └── FileDatabase.cs         Un archivo JSON por usuario
├── Dominio/User.cs             Entidad
├── Contratos/
│   ├── ValidateUserRequest.cs  DTO de entrada
│   ├── UserDto.cs              DTO de salida: el usuario SIN contraseña
│   └── (DataBase y las excepciones viven en este namespace)
└── Password/PasswordHash.cs    PBKDF2

tests/User.Api.Core.Tests/      121 pruebas unitarias (xUnit)
```

El controlador solo traduce: recibe la petición, llama al servicio y convierte su
resultado en un status code. Los servicios no saben nada de HTTP, y hablan con la
persistencia únicamente a través de `DataBase.Instance`, sin conocer qué motor está activo.

---

## Persistencia intercambiable

Las dos implementaciones **conviven en el código**; cuál se usa se decide al
arrancar, leyendo configuración:

```csharp
// Program.cs
var provider = builder.Configuration["Storage:Provider"] ?? "Memory";
DataBase.UseProvider(
    provider.Equals("File", StringComparison.OrdinalIgnoreCase)
        ? new FileDatabase(builder.Configuration["Storage:Path"])
        : new MemoryDatabase());
```

### Configuración

```jsonc
// appsettings.json
"Storage": {
  "Provider": "File",   // "Memory" | "File"
  "Path": ""            // vacío = <carpeta de la app>/data/users
}
```

### Cómo cambiar de motor

Hay tres formas, y **ganan en este orden** (la de abajo pisa a la de arriba):

```bash
# 1. appsettings.json  -> valor por defecto del repo: "File"

# 2. Variable de entorno (el doble guion bajo separa las secciones del JSON)
Storage__Provider=Memory dotnet run --project src/User.Api.Core

# 3. Argumento de línea de comandos (máxima prioridad)
dotnet run --project src/User.Api.Core -- --Storage:Provider=Memory
```

En Docker se pasa como variable de entorno, y es lo que ya trae el `Dockerfile`:

```bash
docker run -e Storage__Provider=Memory -p 8080:8080 pradita777/users:latest
```

### Cómo saber cuál está activo

La app lo escribe en el log al arrancar:

```
info: Persistencia activa: FileDatabase en /app/data/users
info: Persistencia activa: MemoryDatabase
```

```bash
docker logs <contenedor> | grep "Persistencia activa"
```

La prueba definitiva: crea un usuario, reinicia y consulta. Si sigue ahí es
`FileDatabase`; si desapareció, `MemoryDatabase`.

| Motor | Dónde guarda | Sobrevive al reinicio |
|---|---|---|
| `MemoryDatabase` | `List<User>` estática | No |
| `FileDatabase` | `<Path>/<username>.json` | Sí |

`FileDatabase` crea un archivo por usuario, con el username como nombre:

```
data/users/
├── beautifulpanda667.json
└── adalove.json
```

Sin parámetro, `GetJson` recorre la carpeta y devuelve un array con todos.

---

## Seguridad de contraseñas

- **PBKDF2-SHA256, 100 000 iteraciones**, salida de 32 bytes en Base64.
- El **salt es el username**, como pide el enunciado. Esto evita que dos usuarios
  con la misma contraseña compartan hash.
- `CreateUserBusiness` **no** hashea: devuelve la contraseña en claro para que el
  cliente pueda enviarla a `SaveUser`. El hasheo ocurre en un solo sitio,
  `SaveUserBusiness`, justo antes de persistir.
- Al validar, el salt es el **username almacenado**, no el que envía el cliente.
  Como la búsqueda ignora mayúsculas, usar el del cliente haría que
  `ADALOVE` fallara con 403 pese a ser correcto. Hay tests que cubren ese caso.

---

## Pruebas

```bash
dotnet test
```

```
Correctas! - Con error: 0, Superado: 121, Omitido: 0, Total: 121
```

| Suite | Cubre |
|---|---|
| `PasswordHashTests` | Determinismo, salt por usuario, longitud, validación |
| `MemoryDatabaseTests` | Alta, duplicados, búsqueda, formato del JSON |
| `FileDatabaseTests` | Archivo por usuario, path traversal, archivo corrupto, persistencia |
| `DataBaseTests` | Singleton, `UseProvider`, equivalencia entre motores |
| `CreateUserBusinessTests` | Mapeo, respuestas vacías, errores HTTP, fecha inválida |
| `SaveUserBusinessTests` | Hasheo, duplicados, traducción de excepciones a `ServiceState` |
| `GetUserBusinessTests` | Uno vs. todos, JSON válido |
| `ValidateUserBusinessTests` | Los tres desenlaces, mayúsculas, ambos motores |
| `UsersControllerTests` | Status codes de los 4 endpoints + flujo completo |

Los tests de `CreateUserBusiness` **no salen a internet**: usan un
`HttpMessageHandler` falso, lo que permite reproducir a voluntad respuestas que en
la vida real no se pueden forzar (500, `results` vacío, fecha inválida).

> **Nota:** el paralelismo de xUnit está desactivado a propósito
> (`DisableTestParallelization`). El proyecto usa un singleton y una lista estática,
> que son estado global compartido: sin esto los tests se pisarían entre sí.

---

## Docker y despliegue en VM

La imagen está publicada en Docker Hub y es de acceso público:

**https://hub.docker.com/r/pradita777/users**

| | |
|---|---|
| Imagen | `pradita777/users:latest` |
| Tamaño | 95 MB |
| Base | `mcr.microsoft.com/dotnet/aspnet:10.0` |
| Usuario | no-root |
| Puerto | 8080 |

En la VM no hace falta clonar el repo ni instalar el SDK:

```bash
docker pull pradita777/users:latest
docker run -d -p 8080:8080 -v user-data:/app/data/users pradita777/users:latest
```

Para construirla localmente:

```bash
docker compose up -d --build
```

| Recurso | URL |
|---|---|
| API | http://\<ip-vm\>:8080/api/v1/users |
| Swagger UI | http://\<ip-vm\>:8080/swagger |

O sin compose:

```bash
docker build -t summit-user-api .
docker run -d -p 8080:8080 -v user-data:/app/data/users summit-user-api
```

El [`Dockerfile`](Dockerfile) es multi-etapa: el SDK (~800 MB) solo compila y no
llega a la imagen final, que lleva únicamente el runtime de ASP.NET. Corre como
usuario **no-root** y escucha en el **8080** (un usuario sin privilegios no puede
abrir puertos por debajo de 1024).

> **El volumen no es opcional.** Sin `-v user-data:/app/data/users`, los archivos
> de los usuarios viven dentro del contenedor y se pierden al recrearlo.

En la VM, abre el puerto en el firewall:

```bash
sudo ufw allow 8080/tcp
```

---

## Decisiones de diseño

**`ControllerBase`, no `Controller`.** La plantilla genera `Controller`, que añade
soporte de vistas Razor. En una API no se usan, y su `return View()` lanzaría
excepción en runtime porque no hay carpeta `Views/`.

**`Content()` en vez de `Ok()` en `GetUsers`.** El servicio devuelve un `string`
que ya es JSON. Con `Ok()`, ASP.NET lo serializaría otra vez y el cliente recibiría
una cadena escapada (`"{\"id\":...}"`).

**`Problem(statusCode: 403)` en vez de `Forbid()`.** `Forbid()` delega en el sistema
de autenticación; como no hay ninguno configurado, lanzaría `InvalidOperationException`
y devolvería 500 en lugar de 403.

**El singleton se conserva, pero configurable.** El enunciado pide `DataBase.Instance`.
En vez de hardcodear qué implementación devuelve, `UseProvider()` la fija una sola
vez al arrancar. Así el patrón se mantiene y las dos bases conviven.

**Nombres de archivo en minúsculas.** Linux distingue mayúsculas en los nombres de
archivo y Windows no. Sin normalizar, `Pepe` y `pepe` serían dos usuarios distintos
en la VM y el mismo en Windows.

**El username se valida antes de tocar el disco.** Llega en el body de la petición;
concatenarlo a ciegas permitiría que `"username": "../../algo"` escribiera fuera de
la carpeta de datos.

**`AddHttpClient<CreateUserBusiness>()`.** Un `HttpClient` por petición agota los
sockets; `IHttpClientFactory` recicla las conexiones y además hace la clase testeable.

---

## Limitaciones conocidas

Son deliberadas dado el alcance de la prueba, no descuidos:

- **`GenerateUser` devuelve la contraseña en claro.** Es inherente al flujo que pide
  el enunciado: el cliente necesita esa contraseña para enviarla luego a `SaveUser`.
  El resto de endpoints usa `UserDto` y no la expone nunca.
- **Credenciales incorrectas devuelven 403.** El código estándar sería **401**
  (403 significa "sé quién eres, pero no tienes permiso"). Se implementó 403 porque
  el enunciado lo pide explícitamente.
- **`FileDatabase` no escala.** Listar todos los usuarios lee la carpeta entera en
  cada petición. Para el volumen de una prueba técnica es irrelevante.
- **Swagger UI queda expuesto en producción**, a propósito, para poder probar la API
  en la VM. En un despliegue real se restringiría.
- **Sin autenticación.** Todos los endpoints son públicos.
