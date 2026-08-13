using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using User.Api.Core.Contratos;
using User.Api.Core.Controllers;
using User.Api.Core.Db;
using User.Api.Core.Servicios;

namespace User.Api.Core.Tests
{
    public class UsersControllerTests : EstadoLimpioTestBase
    {
        private static UsersController Controller(string randomUserJson = RandomUserJson.Valido)
            => new(new CreateUserBusiness(new HandlerFalso(randomUserJson).ComoHttpClient()),
                   new GetUserBusiness(),
                   new ValidateUserBusiness());

        private static void GuardarUsuario(string username, string password)
            => new SaveUserBusiness(UsuarioDePrueba.Crear(username, password)).Process();

        // ---------- GenerateUser ----------

        [Fact]
        public async Task GenerateUser_DevuelveOkConElUsuario()
        {
            var resultado = await Controller().GenerateUser();

            var ok = Assert.IsType<OkObjectResult>(resultado.Result);
            var user = Assert.IsType<Dominio.User>(ok.Value);
            Assert.Equal("adalove", user.Username);
        }

        [Fact]
        public async Task GenerateUser_NoPersisteNada()
        {
            await Controller().GenerateUser();

            Assert.Empty(MemoryDatabase.UsersList);
        }

        [Fact]
        public async Task GenerateUser_SinResultados_Devuelve502()
        {
            var resultado = await Controller(RandomUserJson.SinResultados).GenerateUser();

            var problema = Assert.IsType<ObjectResult>(resultado.Result);
            Assert.Equal(StatusCodes.Status502BadGateway, problema.StatusCode);
        }

        // ---------- GetUsers ----------

        [Fact]
        public void GetUsers_DevuelveContentResultConTipoJson()
        {
            // Content y no Ok: el negocio ya devuelve una cadena JSON y Ok()
            // la serializaría otra vez, entregándola escapada.
            GuardarUsuario("adalove", "secreto");

            var resultado = Controller().GetUsers("adalove");

            var content = Assert.IsType<ContentResult>(resultado);
            Assert.Equal("application/json", content.ContentType);
            Assert.Contains("\"username\": \"adalove\"", content.Content);
        }

        [Fact]
        public void GetUsers_SinUsername_DevuelveUnArray()
        {
            GuardarUsuario("adalove", "secreto");
            GuardarUsuario("otrouser", "secreto");

            var content = Assert.IsType<ContentResult>(Controller().GetUsers(null));

            Assert.StartsWith("[", content.Content!.TrimStart());
        }

        [Fact]
        public void GetUsers_UsuarioInexistente_DevuelveObjetoVacio()
        {
            var content = Assert.IsType<ContentResult>(Controller().GetUsers("nadie"));

            Assert.Equal("{}", content.Content);
        }

        // ---------- SaveUser ----------

        [Fact]
        public void SaveUser_Devuelve201ConLocation()
        {
            var resultado = Controller().SaveUser(UsuarioDePrueba.Crear("adalove"));

            var creado = Assert.IsType<CreatedAtActionResult>(resultado.Result);
            Assert.Equal(nameof(UsersController.GetUsers), creado.ActionName);
            Assert.Equal("adalove", creado.RouteValues!["username"]);
        }

        [Fact]
        public void SaveUser_Persiste()
        {
            Controller().SaveUser(UsuarioDePrueba.Crear("adalove"));

            Assert.Single(MemoryDatabase.UsersList);
        }

        [Fact]
        public void SaveUser_Duplicado_Devuelve409()
        {
            Controller().SaveUser(UsuarioDePrueba.Crear("adalove"));

            var resultado = Controller().SaveUser(UsuarioDePrueba.Crear("adalove"));

            Assert.IsType<ConflictObjectResult>(resultado.Result);
        }

        [Fact]
        public void SaveUser_NoDevuelveLaContraseñaEnClaro()
        {
            var user = UsuarioDePrueba.Crear("adalove", "secreto");

            Controller().SaveUser(user);

            Assert.NotEqual("secreto", user.Password);
        }

        [Fact]
        public void SaveUser_DevuelveUnUserDtoSinContraseña()
        {
            var resultado = Controller().SaveUser(UsuarioDePrueba.Crear("adalove", "secreto"));

            var creado = Assert.IsType<CreatedAtActionResult>(resultado.Result);
            var dto = Assert.IsType<UserDto>(creado.Value);
            Assert.Equal("adalove", dto.Username);
            Assert.DoesNotContain("Password", typeof(UserDto).GetProperties().Select(p => p.Name));
        }

        [Fact]
        public void SaveUser_UsernameInvalido_Devuelve400YNo409()
        {
            // Antes esto devolvía 409 "¿username duplicado?", que era falso.
            using var carpeta = new CarpetaTemporal();
            DataBase.UseProvider(new FileDatabase(carpeta.Ruta));

            var resultado = Controller().SaveUser(UsuarioDePrueba.Crear("../../hackeado"));

            Assert.IsType<BadRequestObjectResult>(resultado.Result);
        }

        [Fact]
        public void SaveUser_Duplicado_ExplicaElMotivoReal()
        {
            Controller().SaveUser(UsuarioDePrueba.Crear("adalove"));

            var resultado = Controller().SaveUser(UsuarioDePrueba.Crear("adalove"));

            var conflicto = Assert.IsType<ConflictObjectResult>(resultado.Result);
            Assert.Contains("adalove", conflicto.Value!.ToString());
        }

        // ---------- ValidateUser ----------

        [Fact]
        public void ValidateUser_CredencialesCorrectas_Devuelve200()
        {
            GuardarUsuario("adalove", "secreto");

            var resultado = Controller().ValidateUser(
                new ValidateUserRequest { Username = "adalove", Password = "secreto" });

            Assert.IsType<OkObjectResult>(resultado);
        }

        [Fact]
        public void ValidateUser_UsuarioInexistente_Devuelve404()
        {
            var resultado = Controller().ValidateUser(
                new ValidateUserRequest { Username = "nadie", Password = "secreto" });

            Assert.IsType<NotFoundObjectResult>(resultado);
        }

        [Fact]
        public void ValidateUser_ClaveIncorrecta_Devuelve403()
        {
            GuardarUsuario("adalove", "secreto");

            var resultado = Controller().ValidateUser(
                new ValidateUserRequest { Username = "adalove", Password = "equivocada" });

            var problema = Assert.IsType<ObjectResult>(resultado);
            Assert.Equal(StatusCodes.Status403Forbidden, problema.StatusCode);
        }

        [Fact]
        public void ValidateUser_ClaveIncorrecta_NoUsaForbid()
        {
            // Forbid() delega en el sistema de autenticación, que aquí no existe:
            // lanzaría InvalidOperationException y devolvería 500 en vez de 403.
            GuardarUsuario("adalove", "secreto");

            var resultado = Controller().ValidateUser(
                new ValidateUserRequest { Username = "adalove", Password = "equivocada" });

            Assert.IsNotType<ForbidResult>(resultado);
        }

        // ---------- Flujo completo ----------

        [Fact]
        public async Task FlujoCompleto_GenerarGuardarValidarConsultar()
        {
            using var carpeta = new CarpetaTemporal();
            DataBase.UseProvider(new FileDatabase(carpeta.Ruta));
            var controller = Controller();

            var generado = (await controller.GenerateUser()).Result as OkObjectResult;
            var user = Assert.IsType<Dominio.User>(generado!.Value);
            var claveEnClaro = user.Password;

            Assert.IsType<CreatedAtActionResult>(controller.SaveUser(user).Result);

            Assert.IsType<OkObjectResult>(controller.ValidateUser(
                new ValidateUserRequest { Username = user.Username, Password = claveEnClaro }));

            var content = Assert.IsType<ContentResult>(controller.GetUsers(user.Username));
            Assert.Contains(user.Username, content.Content);
            Assert.DoesNotContain(claveEnClaro, content.Content);
        }
    }
}
