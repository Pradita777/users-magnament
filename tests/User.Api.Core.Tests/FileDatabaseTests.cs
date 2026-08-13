using System.Text.Json;
using User.Api.Core.Contratos;
using User.Api.Core.Db;

namespace User.Api.Core.Tests
{
    public class FileDatabaseTests : EstadoLimpioTestBase
    {
        [Fact]
        public void ExecuteNonQuery_CreaUnArchivoLlamadoComoElUsername()
        {
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);

            db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));

            Assert.True(File.Exists(Path.Combine(carpeta.Ruta, "adalove.json")));
        }

        [Fact]
        public void ExecuteNonQuery_GuardaLosDatosEnJson()
        {
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);
            var user = UsuarioDePrueba.Crear("adalove");

            db.ExecuteNonQuery(user);

            var contenido = File.ReadAllText(Path.Combine(carpeta.Ruta, "adalove.json"));
            using var doc = JsonDocument.Parse(contenido);
            Assert.Equal("adalove", doc.RootElement.GetProperty("username").GetString());
            Assert.Equal("Ada", doc.RootElement.GetProperty("firstName").GetString());
            Assert.Equal(user.Id, doc.RootElement.GetProperty("id").GetGuid());
        }

        [Fact]
        public void ExecuteNonQuery_NombreDeArchivoEnMinusculas()
        {
            // Linux distingue mayúsculas en los nombres de archivo y Windows no:
            // sin normalizar, "Ada" y "ada" serían dos usuarios en la VM y uno solo aquí.
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);

            db.ExecuteNonQuery(UsuarioDePrueba.Crear("AdaLove"));

            Assert.True(File.Exists(Path.Combine(carpeta.Ruta, "adalove.json")));
        }

        [Fact]
        public void ExecuteNonQuery_UsernameDuplicado_Lanza()
        {
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);
            db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));

            Assert.Throws<DuplicateUsernameException>(
                () => db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove")));
        }

        [Fact]
        public void ExecuteNonQuery_DuplicadoConOtraCapitalizacion_TambienLanza()
        {
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);
            db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));

            Assert.Throws<DuplicateUsernameException>(
                () => db.ExecuteNonQuery(UsuarioDePrueba.Crear("ADALOVE")));
        }

        [Fact]
        public void ExecuteNonQuery_UsuarioNulo_NoCreaArchivoNiLanza()
        {
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);

            db.ExecuteNonQuery(null!);

            Assert.Empty(Directory.GetFiles(carpeta.Ruta));
        }

        [Theory]
        [InlineData("../../hackeado")]
        [InlineData("..\\..\\hackeado")]
        [InlineData("carpeta/otro")]
        [InlineData("con:dospuntos")]
        public void ExecuteNonQuery_UsernamePeligroso_LanzaYNoEscribeFuera(string username)
        {
            // El username llega en el body de la petición: concatenarlo a ciegas
            // permitiría escribir fuera de la carpeta de datos.
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);

            Assert.Throws<InvalidUsernameException>(
                () => db.ExecuteNonQuery(UsuarioDePrueba.Crear(username)));

            Assert.Empty(Directory.GetFiles(carpeta.Ruta, "*", SearchOption.AllDirectories));
        }

        [Fact]
        public void Find_LeeElUsuarioDelArchivo()
        {
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);
            db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove", "hash-guardado"));

            var encontrado = db.Find("adalove");

            Assert.NotNull(encontrado);
            Assert.Equal("Lovelace", encontrado.LastName);
            Assert.Equal("hash-guardado", encontrado.Password);
        }

        [Fact]
        public void Find_IgnoraMayusculas()
        {
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);
            db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));

            Assert.NotNull(db.Find("ADALOVE"));
        }

        [Fact]
        public void Find_UsuarioInexistente_DevuelveNull()
        {
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);

            Assert.Null(db.Find("nadie"));
        }

        [Fact]
        public void GetJson_ConUsername_LeeSoloEseArchivo()
        {
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);
            db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));
            db.ExecuteNonQuery(UsuarioDePrueba.Crear("otrouser"));

            var json = db.GetJson("adalove");

            using var doc = JsonDocument.Parse(json);
            Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);
            Assert.Equal("adalove", doc.RootElement.GetProperty("username").GetString());
        }

        [Fact]
        public void GetJson_SinUsername_LeeTodosLosArchivos()
        {
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);
            db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));
            db.ExecuteNonQuery(UsuarioDePrueba.Crear("otrouser"));
            db.ExecuteNonQuery(UsuarioDePrueba.Crear("tercero"));

            var json = db.GetJson((string?)null);

            using var doc = JsonDocument.Parse(json);
            Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);
            Assert.Equal(3, doc.RootElement.GetArrayLength());
        }

        [Fact]
        public void GetJson_CarpetaVacia_DevuelveArrayVacio()
        {
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);

            using var doc = JsonDocument.Parse(db.GetJson((string?)null));
            Assert.Equal(0, doc.RootElement.GetArrayLength());
        }

        [Fact]
        public void GetJson_UsuarioInexistente_DevuelveObjetoVacio()
        {
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);

            Assert.Equal("{}", db.GetJson("nadie"));
        }

        [Fact]
        public void GetJson_ArchivoCorrupto_NoTumbaElListado()
        {
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);
            db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));
            File.WriteAllText(Path.Combine(carpeta.Ruta, "roto.json"), "{ esto no es json");

            var json = db.GetJson((string?)null);

            using var doc = JsonDocument.Parse(json);
            Assert.Equal(1, doc.RootElement.GetArrayLength());
        }

        [Fact]
        public void GetJson_NoExponeLaContraseña_AunqueElArchivoLaTenga()
        {
            // El archivo SÍ guarda el hash (hace falta para validar credenciales),
            // pero la consulta no lo devuelve.
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);
            db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove", "hash-secreto"));

            Assert.Contains("hash-secreto", File.ReadAllText(Path.Combine(carpeta.Ruta, "adalove.json")));

            Assert.DoesNotContain("hash-secreto", db.GetJson("adalove"));
            Assert.DoesNotContain("hash-secreto", db.GetJson((string?)null));
        }

        [Theory]
        [InlineData("../../hackeado")]
        [InlineData("con:dospuntos")]
        public void Consultar_UsernameInvalido_DevuelveVacioEnVezDeLanzar(string username)
        {
            // Un GET con basura en el query string es "no existe", no un error 500.
            using var carpeta = new CarpetaTemporal();
            var db = new FileDatabase(carpeta.Ruta);

            Assert.Null(db.Find(username));
            Assert.Equal("{}", db.GetJson(username));
        }

        [Fact]
        public void LosDatosSobrevivenAUnaNuevaInstancia()
        {
            // Es la razón de ser de FileDatabase frente a MemoryDatabase:
            // simula el reinicio de la aplicación.
            using var carpeta = new CarpetaTemporal();
            new FileDatabase(carpeta.Ruta).ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));

            var otraInstancia = new FileDatabase(carpeta.Ruta);

            Assert.NotNull(otraInstancia.Find("adalove"));
        }

        [Fact]
        public void Constructor_CreaLaCarpetaSiNoExiste()
        {
            using var carpeta = new CarpetaTemporal();
            var subcarpeta = Path.Combine(carpeta.Ruta, "no", "existe", "todavia");

            var db = new FileDatabase(subcarpeta);

            Assert.True(Directory.Exists(subcarpeta));
            Assert.Equal(subcarpeta, db.StoragePath);
        }

        [Fact]
        public void Constructor_SinRuta_UsaLaCarpetaPorDefecto()
        {
            var db = new FileDatabase(null);

            Assert.Contains(Path.Combine("data", "users"), db.StoragePath);
        }
    }
}
