using User.Api.Core.Contratos;
using User.Api.Core.Db;
using User.Api.Core.Servicios;

namespace User.Api.Core.Tests
{
    public class ValidateUserBusinessTests : EstadoLimpioTestBase
    {
        private readonly ValidateUserBusiness _negocio = new();

        /// <summary>Guarda un usuario pasando por SaveUserBusiness, que es quien hashea.</summary>
        private static void GuardarUsuario(string username, string password)
            => new SaveUserBusiness(UsuarioDePrueba.Crear(username, password)).Process();

        [Fact]
        public void Process_CredencialesCorrectas_DevuelveValid()
        {
            GuardarUsuario("adalove", "secreto");

            Assert.Equal(ValidationState.Valid, _negocio.Process("adalove", "secreto"));
        }

        [Fact]
        public void Process_ClaveIncorrecta_DevuelveInvalidPassword()
        {
            GuardarUsuario("adalove", "secreto");

            Assert.Equal(ValidationState.InvalidPassword, _negocio.Process("adalove", "equivocada"));
        }

        [Fact]
        public void Process_UsuarioInexistente_DevuelveNotFound()
        {
            Assert.Equal(ValidationState.NotFound, _negocio.Process("nadie", "secreto"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Process_UsernameVacio_DevuelveNotFound(string? username)
        {
            GuardarUsuario("adalove", "secreto");

            Assert.Equal(ValidationState.NotFound, _negocio.Process(username!, "secreto"));
        }

        [Fact]
        public void Process_ClaveVacia_DevuelveInvalidPassword()
        {
            GuardarUsuario("adalove", "secreto");

            Assert.Equal(ValidationState.InvalidPassword, _negocio.Process("adalove", string.Empty));
        }

        [Theory]
        [InlineData("ADALOVE")]
        [InlineData("AdaLove")]
        public void Process_UsernameConOtraCapitalizacion_SigueSiendoValido(string username)
        {
            // El salt del hash es el username ALMACENADO. Si se usara el que manda
            // el cliente, este caso daría InvalidPassword (403) siendo correcto.
            GuardarUsuario("adalove", "secreto");

            Assert.Equal(ValidationState.Valid, _negocio.Process(username, "secreto"));
        }

        [Fact]
        public void Process_NoConfundeUsuariosConLaMismaClave()
        {
            GuardarUsuario("adalove", "secreto");
            GuardarUsuario("otrouser", "secreto");

            Assert.Equal(ValidationState.Valid, _negocio.Process("adalove", "secreto"));
            Assert.Equal(ValidationState.Valid, _negocio.Process("otrouser", "secreto"));
        }

        [Fact]
        public void Process_FuncionaIgualConFileDatabase()
        {
            using var carpeta = new CarpetaTemporal();
            DataBase.UseProvider(new FileDatabase(carpeta.Ruta));
            GuardarUsuario("adalove", "secreto");

            Assert.Equal(ValidationState.Valid, _negocio.Process("adalove", "secreto"));
            Assert.Equal(ValidationState.InvalidPassword, _negocio.Process("adalove", "mala"));
            Assert.Equal(ValidationState.NotFound, _negocio.Process("nadie", "secreto"));
        }
    }
}
