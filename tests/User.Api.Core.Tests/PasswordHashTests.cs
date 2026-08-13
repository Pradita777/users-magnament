using User.Api.Core.Password;

namespace User.Api.Core.Tests
{
    public class PasswordHashTests
    {
        [Fact]
        public void Generate_EsDeterminista()
        {
            var a = PasswordHash.Generate("adalove", "secreto");
            var b = PasswordHash.Generate("adalove", "secreto");

            Assert.Equal(a, b);
        }

        [Fact]
        public void Generate_NoDevuelveLaContraseñaEnClaro()
        {
            var hash = PasswordHash.Generate("adalove", "secreto");

            Assert.NotEqual("secreto", hash);
            Assert.DoesNotContain("secreto", hash, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Generate_MismaClaveDistintoUsuario_DaHashDistinto()
        {
            // El username es el salt: si no lo fuera, dos usuarios con la misma
            // contraseña tendrían el mismo hash y una tabla rainbow los rompería juntos.
            var a = PasswordHash.Generate("adalove", "secreto");
            var b = PasswordHash.Generate("otrouser", "secreto");

            Assert.NotEqual(a, b);
        }

        [Fact]
        public void Generate_EsSensibleAMayusculasEnElSalt()
        {
            // Documenta POR QUÉ ValidateUserBusiness usa el username almacenado
            // y no el que manda el cliente.
            var minusculas = PasswordHash.Generate("adalove", "secreto");
            var mayusculas = PasswordHash.Generate("ADALOVE", "secreto");

            Assert.NotEqual(minusculas, mayusculas);
        }

        [Fact]
        public void Generate_UsernameNulo_NoLanza()
        {
            var hash = PasswordHash.Generate(null!, "secreto");

            Assert.False(string.IsNullOrEmpty(hash));
        }

        [Fact]
        public void Generate_DevuelveBase64De32Bytes()
        {
            var hash = PasswordHash.Generate("adalove", "secreto");

            var bytes = Convert.FromBase64String(hash);
            Assert.Equal(32, bytes.Length);
        }

        [Fact]
        public void Validate_ClaveCorrecta_DevuelveTrue()
        {
            var hash = PasswordHash.Generate("adalove", "secreto");

            Assert.True(PasswordHash.Validate("adalove", "secreto", hash));
        }

        [Fact]
        public void Validate_ClaveIncorrecta_DevuelveFalse()
        {
            var hash = PasswordHash.Generate("adalove", "secreto");

            Assert.False(PasswordHash.Validate("adalove", "equivocada", hash));
        }

        [Fact]
        public void Validate_UsernameDistinto_DevuelveFalse()
        {
            var hash = PasswordHash.Generate("adalove", "secreto");

            Assert.False(PasswordHash.Validate("otrouser", "secreto", hash));
        }

        [Fact]
        public void Validate_HashVacio_DevuelveFalse()
        {
            Assert.False(PasswordHash.Validate("adalove", "secreto", string.Empty));
        }

        [Fact]
        public void SobrecargasLegacy_EquivalenAUsarSaltVacio()
        {
            var conSaltVacio = PasswordHash.Generate(string.Empty, "secreto");
            var legacy = PasswordHash.Generate("secreto");

            Assert.Equal(conSaltVacio, legacy);
            Assert.True(PasswordHash.Validate("secreto", legacy));
        }
    }
}
