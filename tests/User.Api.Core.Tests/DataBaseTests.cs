using System.Text.Json;
using User.Api.Core.Contratos;
using User.Api.Core.Db;

namespace User.Api.Core.Tests
{
    public class DataBaseTests : EstadoLimpioTestBase
    {
        [Fact]
        public void Instance_DevuelveSiempreLaMismaReferencia()
        {
            Assert.Same(DataBase.Instance, DataBase.Instance);
            Assert.Same(DataBase.Instance, DataBase.GetInstance());
        }

        [Fact]
        public void UseProvider_CambiaElMotorActivo()
        {
            using var carpeta = new CarpetaTemporal();

            DataBase.UseProvider(new FileDatabase(carpeta.Ruta));

            Assert.IsType<FileDatabase>(DataBase.Instance);
        }

        [Fact]
        public void UseProvider_PermiteVolverAMemoria()
        {
            using var carpeta = new CarpetaTemporal();
            DataBase.UseProvider(new FileDatabase(carpeta.Ruta));

            DataBase.UseProvider(new MemoryDatabase());

            Assert.IsType<MemoryDatabase>(DataBase.Instance);
        }

        [Fact]
        public void UseProvider_Nulo_Lanza()
        {
            Assert.Throws<ArgumentNullException>(() => DataBase.UseProvider(null!));
        }

        [Fact]
        public void ElMotorActivoEsTransparenteParaQuienLoUsa()
        {
            // Mismo código llamante, dos motores distintos, mismo resultado.
            // Es lo que permite que las dos clases convivan.
            using var carpeta = new CarpetaTemporal();

            foreach (DataBase motor in new DataBase[] { new MemoryDatabase(), new FileDatabase(carpeta.Ruta) })
            {
                MemoryDatabase.UsersList.Clear();
                DataBase.UseProvider(motor);

                DataBase.Instance.ExecuteNonQuery(UsuarioDePrueba.Crear("adalove"));

                Assert.NotNull(DataBase.Instance.Find("adalove"));
                using var doc = JsonDocument.Parse(DataBase.Instance.GetJson("adalove"));
                Assert.Equal("adalove", doc.RootElement.GetProperty("username").GetString());
            }
        }

        [Fact]
        public void JsonOptions_UsaCamelCaseYNoEscapaAcentos()
        {
            var json = JsonSerializer.Serialize(new { nombre = "Lysgård" }, DataBase.JsonOptions);

            Assert.Contains("Lysgård", json);
            Assert.DoesNotContain("\\u", json);
        }
    }
}
