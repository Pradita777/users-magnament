using System.Text.Json;
using User.Api.Core.Contratos;
using User.Api.Core.Db;
using User.Api.Core.Servicios;

namespace User.Api.Core.Tests
{
    public class GetUserBusinessTests : EstadoLimpioTestBase
    {
        private readonly GetUserBusiness _negocio = new();

        [Fact]
        public void Process_ConUsername_DevuelveEseUsuario()
        {
            DataBase.Instance.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));
            DataBase.Instance.ExecuteNonQuery(UsuarioDePrueba.Crear("otrouser"));

            using var doc = JsonDocument.Parse(_negocio.Process("adalove"));

            Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);
            Assert.Equal("adalove", doc.RootElement.GetProperty("username").GetString());
        }

        [Fact]
        public void Process_SinUsername_DevuelveTodos()
        {
            DataBase.Instance.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));
            DataBase.Instance.ExecuteNonQuery(UsuarioDePrueba.Crear("otrouser"));

            using var doc = JsonDocument.Parse(_negocio.Process(null));

            Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);
            Assert.Equal(2, doc.RootElement.GetArrayLength());
        }

        [Fact]
        public void Process_UsuarioInexistente_DevuelveObjetoVacio()
        {
            Assert.Equal("{}", _negocio.Process("nadie"));
        }

        [Fact]
        public void Process_DevuelveJsonValido()
        {
            // El controller lo entrega con Content(json, "application/json") sin
            // volver a serializar, así que debe salir de aquí ya bien formado.
            DataBase.Instance.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));

            var excepcion = Record.Exception(() => JsonDocument.Parse(_negocio.Process("adalove")));

            Assert.Null(excepcion);
        }

        [Fact]
        public void Process_UsaElMotorActivo()
        {
            using var carpeta = new CarpetaTemporal();
            DataBase.UseProvider(new FileDatabase(carpeta.Ruta));
            DataBase.Instance.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));

            using var doc = JsonDocument.Parse(_negocio.Process("adalove"));

            Assert.Equal("adalove", doc.RootElement.GetProperty("username").GetString());
        }
    }
}
