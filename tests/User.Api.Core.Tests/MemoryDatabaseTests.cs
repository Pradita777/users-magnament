using System.Text.Json;
using User.Api.Core.Contratos;
using User.Api.Core.Db;

namespace User.Api.Core.Tests
{
    public class MemoryDatabaseTests : EstadoLimpioTestBase
    {
        private readonly MemoryDatabase _db = new();

        [Fact]
        public void ExecuteNonQuery_GuardaElUsuario()
        {
            var user = UsuarioDePrueba.Crear();

            _db.ExecuteNonQuery(user);

            Assert.Single(MemoryDatabase.UsersList);
            Assert.Equal("adalove", MemoryDatabase.UsersList[0].Username);
        }

        [Fact]
        public void ExecuteNonQuery_ActualizaCurrentUser()
        {
            var user = UsuarioDePrueba.Crear();

            _db.ExecuteNonQuery(user);

            Assert.Same(user, _db.CurrentUser);
        }

        [Fact]
        public void ExecuteNonQuery_UsuarioNulo_NoGuardaNiLanza()
        {
            _db.ExecuteNonQuery(null!);

            Assert.Empty(MemoryDatabase.UsersList);
        }

        [Fact]
        public void ExecuteNonQuery_UsernameDuplicado_Lanza()
        {
            _db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));

            Assert.Throws<DuplicateUsernameException>(
                () => _db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove")));
        }

        [Fact]
        public void ExecuteNonQuery_DuplicadoConOtraCapitalizacion_TambienLanza()
        {
            _db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));

            Assert.Throws<DuplicateUsernameException>(
                () => _db.ExecuteNonQuery(UsuarioDePrueba.Crear("ADALOVE")));
        }

        [Fact]
        public void Find_UsuarioExistente_LoDevuelve()
        {
            _db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));

            var encontrado = _db.Find("adalove");

            Assert.NotNull(encontrado);
            Assert.Equal("adalove", encontrado.Username);
        }

        [Theory]
        [InlineData("ADALOVE")]
        [InlineData("AdaLove")]
        public void Find_IgnoraMayusculas(string busqueda)
        {
            _db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));

            Assert.NotNull(_db.Find(busqueda));
        }

        [Fact]
        public void Find_UsuarioInexistente_DevuelveNull()
        {
            Assert.Null(_db.Find("nadie"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Find_UsernameVacio_DevuelveNull(string? username)
        {
            _db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));

            Assert.Null(_db.Find(username!));
        }

        [Fact]
        public void GetJson_ConUsername_DevuelveEseUsuario()
        {
            _db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));
            _db.ExecuteNonQuery(UsuarioDePrueba.Crear("otrouser"));

            var json = _db.GetJson("adalove");

            using var doc = JsonDocument.Parse(json);
            Assert.Equal(JsonValueKind.Object, doc.RootElement.ValueKind);
            Assert.Equal("adalove", doc.RootElement.GetProperty("username").GetString());
        }

        [Fact]
        public void GetJson_SinUsername_DevuelveTodos()
        {
            _db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));
            _db.ExecuteNonQuery(UsuarioDePrueba.Crear("otrouser"));

            var json = _db.GetJson((string?)null);

            using var doc = JsonDocument.Parse(json);
            Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);
            Assert.Equal(2, doc.RootElement.GetArrayLength());
        }

        [Fact]
        public void GetJson_UsuarioInexistente_DevuelveObjetoVacio()
        {
            Assert.Equal("{}", _db.GetJson("nadie"));
        }

        [Fact]
        public void GetJson_ListaVacia_DevuelveArrayVacio()
        {
            var json = _db.GetJson((string?)null);

            using var doc = JsonDocument.Parse(json);
            Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);
            Assert.Equal(0, doc.RootElement.GetArrayLength());
        }

        [Fact]
        public void GetJson_UsaCamelCase()
        {
            // El JSON manual anterior devolvía PascalCase y no coincidía con
            // el que serializa ASP.NET en el resto de endpoints.
            _db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));

            var json = _db.GetJson("adalove");

            Assert.Contains("\"firstName\"", json);
            Assert.DoesNotContain("\"FirstName\"", json);
        }

        [Fact]
        public void GetJson_SerializaLaFechaEnIso8601()
        {
            // El formato manual usaba la cultura de la máquina ("4/01/1988 4:54 p. m.").
            _db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));

            var json = _db.GetJson("adalove");

            using var doc = JsonDocument.Parse(json);
            var birthday = doc.RootElement.GetProperty("birthday").GetString();
            Assert.StartsWith("1815-12-10T", birthday);
        }

        [Fact]
        public void GetJson_NoExponeLaContraseña()
        {
            _db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove", "hash-secreto"));

            Assert.DoesNotContain("password", _db.GetJson("adalove"), StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("hash-secreto", _db.GetJson("adalove"));
        }

        [Fact]
        public void GetJson_ListaCompleta_NoExponeLaContraseña()
        {
            _db.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove", "hash-secreto"));
            _db.ExecuteNonQuery(UsuarioDePrueba.Crear("otrouser", "otro-hash"));

            var json = _db.GetJson((string?)null);

            Assert.DoesNotContain("password", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("hash-secreto", json);
        }

        [Fact]
        public void GetJson_UsuarioNulo_DevuelveObjetoVacio()
        {
            Assert.Equal("{}", _db.GetJson((Dominio.User)null!));
        }
    }
}
