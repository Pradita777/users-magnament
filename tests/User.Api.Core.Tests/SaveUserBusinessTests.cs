using User.Api.Core.Contratos;
using User.Api.Core.Db;
using User.Api.Core.Password;
using User.Api.Core.Servicios;

namespace User.Api.Core.Tests
{
    public class SaveUserBusinessTests : EstadoLimpioTestBase
    {
        [Fact]
        public void Process_GuardaElUsuario()
        {
            var negocio = new SaveUserBusiness(UsuarioDePrueba.Crear("adalove"));

            var estado = negocio.Process();

            Assert.Equal(ServiceState.Acepted, estado);
            Assert.Single(MemoryDatabase.UsersList);
        }

        [Fact]
        public void Process_HasheaLaContraseña()
        {
            var user = UsuarioDePrueba.Crear("adalove", "secreto");

            new SaveUserBusiness(user).Process();

            Assert.NotEqual("secreto", user.Password);
            Assert.Equal(PasswordHash.Generate("adalove", "secreto"), user.Password);
        }

        [Fact]
        public void Process_UsuarioNulo_DevuelveInvalid()
        {
            // Invalid y no Rejected: el problema son los datos del cliente (400),
            // no un conflicto con lo ya guardado (409).
            var negocio = new SaveUserBusiness(null!);

            var estado = negocio.Process();

            Assert.Equal(ServiceState.Invalid, estado);
            Assert.Empty(MemoryDatabase.UsersList);
            Assert.NotNull(negocio.ErrorMessage);
        }

        [Fact]
        public void Process_UsernameDuplicado_DevuelveRejected()
        {
            new SaveUserBusiness(UsuarioDePrueba.Crear("adalove")).Process();

            var estado = new SaveUserBusiness(UsuarioDePrueba.Crear("adalove")).Process();

            Assert.Equal(ServiceState.Rejected, estado);
            Assert.Single(MemoryDatabase.UsersList);
        }

        [Fact]
        public void Process_NoPropagaLaExcepcionDeLaBaseDeDatos()
        {
            // La traduce a ServiceState para que el controller responda 409 y no 500.
            new SaveUserBusiness(UsuarioDePrueba.Crear("adalove")).Process();

            var excepcion = Record.Exception(
                () => new SaveUserBusiness(UsuarioDePrueba.Crear("adalove")).Process());

            Assert.Null(excepcion);
        }

        [Fact]
        public void Process_FuncionaIgualConFileDatabase()
        {
            using var carpeta = new CarpetaTemporal();
            DataBase.UseProvider(new FileDatabase(carpeta.Ruta));

            var estado = new SaveUserBusiness(UsuarioDePrueba.Crear("adalove")).Process();

            Assert.Equal(ServiceState.Acepted, estado);
            Assert.True(File.Exists(Path.Combine(carpeta.Ruta, "adalove.json")));
        }

        [Fact]
        public void Process_UsernamePeligrosoEnFileDatabase_DevuelveInvalid()
        {
            using var carpeta = new CarpetaTemporal();
            DataBase.UseProvider(new FileDatabase(carpeta.Ruta));
            var negocio = new SaveUserBusiness(UsuarioDePrueba.Crear("../../hackeado"));

            var estado = negocio.Process();

            Assert.Equal(ServiceState.Invalid, estado);
            Assert.Contains("no válidos", negocio.ErrorMessage);
        }

        [Fact]
        public void Process_UsernameDuplicado_ExplicaElMotivoReal()
        {
            // Antes cualquier fallo devolvía "¿username duplicado?", incluso
            // cuando el username era inválido. Ahora el mensaje corresponde.
            new SaveUserBusiness(UsuarioDePrueba.Crear("adalove")).Process();
            var negocio = new SaveUserBusiness(UsuarioDePrueba.Crear("adalove"));

            negocio.Process();

            Assert.Contains("adalove", negocio.ErrorMessage);
            Assert.Contains("Ya existe", negocio.ErrorMessage);
        }

        [Fact]
        public void Process_Exitoso_NoDejaMensajeDeError()
        {
            var negocio = new SaveUserBusiness(UsuarioDePrueba.Crear("adalove"));

            negocio.Process();

            Assert.Null(negocio.ErrorMessage);
        }

        [Fact]
        public void Constructor_EstadoInicialPorDefectoEsAcepted()
        {
            var negocio = new SaveUserBusiness(UsuarioDePrueba.Crear());

            Assert.Equal(ServiceState.Acepted, negocio.State);
        }

        [Fact]
        public void Constructor_AceptaUnEstadoInicialDistinto()
        {
            var negocio = new SaveUserBusiness(UsuarioDePrueba.Crear(), ServiceState.Rejected);

            Assert.Equal(ServiceState.Rejected, negocio.State);
        }

        [Fact]
        public void Constructor_GuardaElUsuarioRecibido()
        {
            var user = UsuarioDePrueba.Crear();

            var negocio = new SaveUserBusiness(user);

            Assert.Same(user, negocio.User);
        }

        [Fact]
        public void SetState_CambiaElEstado()
        {
            var negocio = new SaveUserBusiness(UsuarioDePrueba.Crear());

            negocio.SetState(ServiceState.Rejected);

            Assert.Equal(ServiceState.Rejected, negocio.State);
        }
    }
}
