using System.Net;
using User.Api.Core.Db;
using User.Api.Core.Servicios;

namespace User.Api.Core.Tests
{
    public class CreateUserBusinessTests : EstadoLimpioTestBase
    {
        private static CreateUserBusiness ConRespuesta(string json, HttpStatusCode status = HttpStatusCode.OK)
            => new(new HandlerFalso(json, status).ComoHttpClient());

        [Fact]
        public async Task Process_MapeaTodosLosCampos()
        {
            var negocio = ConRespuesta(RandomUserJson.Valido);

            var user = await negocio.Process();

            Assert.NotNull(user);
            Assert.Equal("Ada", user.FirstName);
            Assert.Equal("Lovelace", user.LastName);
            Assert.Equal("ada@example.com", user.Email);
            Assert.Equal("adalove", user.Username);
            Assert.Equal(1815, user.Birthday.Year);
        }

        [Fact]
        public async Task Process_AsignaUnIdNuevo()
        {
            var user = await ConRespuesta(RandomUserJson.Valido).Process();

            Assert.NotEqual(Guid.Empty, user!.Id);
        }

        [Fact]
        public async Task Process_DevuelveLaContraseñaEnClaro()
        {
            // Esta clase NO hashea: de eso se encarga SaveUserBusiness al guardar.
            var user = await ConRespuesta(RandomUserJson.Valido).Process();

            Assert.Equal("analytical", user!.Password);
        }

        [Fact]
        public async Task Process_NoGuardaNadaEnLaBaseDeDatos()
        {
            // El enunciado separa generar de guardar: GenerateUser solo consulta.
            await ConRespuesta(RandomUserJson.Valido).Process();

            Assert.Empty(MemoryDatabase.UsersList);
        }

        [Fact]
        public async Task Process_LlamaALaUrlDeRandomUser()
        {
            var handler = new HandlerFalso(RandomUserJson.Valido);

            await new CreateUserBusiness(handler.ComoHttpClient()).Process();

            Assert.Equal(1, handler.LlamadasRecibidas);
            Assert.Equal(CreateUserBusiness.RandomUserUrl, handler.UltimaUrl?.ToString());
        }

        [Fact]
        public async Task Process_SinResultados_DevuelveNull()
        {
            Assert.Null(await ConRespuesta(RandomUserJson.SinResultados).Process());
        }

        [Fact]
        public async Task Process_SinPropiedadResults_DevuelveNull()
        {
            Assert.Null(await ConRespuesta(RandomUserJson.SinPropiedadResults).Process());
        }

        [Fact]
        public async Task Process_FechaInvalida_UsaLaFechaActualEnVezDeLanzar()
        {
            var user = await ConRespuesta(RandomUserJson.FechaInvalida).Process();

            Assert.NotNull(user);
            Assert.Equal(DateTime.UtcNow.Date, user.Birthday.Date);
        }

        [Theory]
        [InlineData(HttpStatusCode.InternalServerError)]
        [InlineData(HttpStatusCode.NotFound)]
        [InlineData(HttpStatusCode.ServiceUnavailable)]
        public async Task Process_ErrorHttp_Lanza(HttpStatusCode status)
        {
            var negocio = ConRespuesta("{}", status);

            await Assert.ThrowsAsync<HttpRequestException>(() => negocio.Process());
        }

        [Fact]
        public async Task Process_JsonMalformado_Lanza()
        {
            var negocio = ConRespuesta("{ esto no es json");

            // ThrowsAny y no Throws: salta JsonReaderException, que hereda de JsonException.
            await Assert.ThrowsAnyAsync<System.Text.Json.JsonException>(() => negocio.Process());
        }
    }
}
