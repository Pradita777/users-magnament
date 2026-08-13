using System.Net;
using System.Text;
using User.Api.Core.Contratos;
using User.Api.Core.Db;

// El proyecto usa un singleton (DataBase.Instance) y una lista estática
// (MemoryDatabase.UsersList). Ese estado es GLOBAL: si xUnit corre las clases de
// test en paralelo, unas pisan los datos de otras y los fallos son intermitentes.
// Desactivar el paralelismo es la consecuencia directa de ese diseño.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace User.Api.Core.Tests
{
    /// <summary>
    /// Deja el estado global limpio antes y después de cada test.
    /// Heredar de esta clase equivale a un setup/teardown.
    /// </summary>
    public abstract class EstadoLimpioTestBase : IDisposable
    {
        protected EstadoLimpioTestBase()
        {
            Limpiar();
        }

        public void Dispose()
        {
            Limpiar();
            GC.SuppressFinalize(this);
        }

        private static void Limpiar()
        {
            MemoryDatabase.UsersList.Clear();
            DataBase.UseProvider(new MemoryDatabase());
        }
    }

    /// <summary>
    /// Carpeta temporal que se borra sola al terminar el test.
    /// Evita que los tests de FileDatabase dejen basura en el disco o se pisen entre sí.
    /// </summary>
    public sealed class CarpetaTemporal : IDisposable
    {
        public string Ruta { get; }

        public CarpetaTemporal()
        {
            Ruta = Path.Combine(Path.GetTempPath(), "userapi-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Ruta);
        }

        public void Dispose()
        {
            try { Directory.Delete(Ruta, recursive: true); }
            catch (IOException) { /* si el SO aún tiene el handle, no es fallo del test */ }
        }
    }

    /// <summary>
    /// HttpMessageHandler falso: devuelve la respuesta que le digas sin salir a la red.
    /// Así se pueden probar los errores de randomuser.me (500, JSON vacío, campos
    /// faltantes) que en la vida real no se pueden reproducir a voluntad.
    /// </summary>
    public sealed class HandlerFalso : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body;

        public int LlamadasRecibidas { get; private set; }
        public Uri? UltimaUrl { get; private set; }

        public HandlerFalso(string body, HttpStatusCode status = HttpStatusCode.OK)
        {
            _body = body;
            _status = status;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LlamadasRecibidas++;
            UltimaUrl = request.RequestUri;

            return Task.FromResult(new HttpResponseMessage(_status)
            {
                Content = new StringContent(_body, Encoding.UTF8, "application/json")
            });
        }

        public HttpClient ComoHttpClient() => new(this);
    }

    /// <summary>Respuestas de ejemplo de randomuser.me.</summary>
    public static class RandomUserJson
    {
        public const string Valido = """
        {
          "results": [{
            "name":  { "first": "Ada", "last": "Lovelace" },
            "email": "ada@example.com",
            "login": { "username": "adalove", "password": "analytical" },
            "dob":   { "date": "1815-12-10T00:00:00.000Z" }
          }]
        }
        """;

        public const string SinResultados = """{ "results": [] }""";

        public const string SinPropiedadResults = """{ "info": { "seed": "abc" } }""";

        public const string FechaInvalida = """
        {
          "results": [{
            "name":  { "first": "Ada", "last": "Lovelace" },
            "email": "ada@example.com",
            "login": { "username": "adalove", "password": "analytical" },
            "dob":   { "date": "no-es-una-fecha" }
          }]
        }
        """;
    }

    /// <summary>Constructor de usuarios de prueba.</summary>
    public static class UsuarioDePrueba
    {
        public static Dominio.User Crear(string username = "adalove", string password = "secreto") => new()
        {
            Id = Guid.NewGuid(),
            FirstName = "Ada",
            LastName = "Lovelace",
            Email = $"{username}@example.com",
            Username = username,
            Password = password,
            Birthday = new DateTime(1815, 12, 10, 0, 0, 0, DateTimeKind.Utc)
        };
    }
}
