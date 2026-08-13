using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace User.Api.Core.Password
{
    public class PasswordHash
    {
        // Genera un hash usando PBKDF2 con el `username` como salt (requerido por el enunciado)
        public static string Generate(string username, string password)
        {
            if (username == null) username = string.Empty;
            var salt = System.Text.Encoding.UTF8.GetBytes(username);

            using var derive = new System.Security.Cryptography.Rfc2898DeriveBytes(
                password,
                salt,
                100_000,
                System.Security.Cryptography.HashAlgorithmName.SHA256);

            var hash = derive.GetBytes(32);
            return Convert.ToBase64String(hash);
        }

        // Valida una contraseña usando el username y el hash almacenado
        public static bool Validate(string username, string password, string hashedPassword)
        {
            var hashOfInput = Generate(username, password);
            return StringComparer.Ordinal.Compare(hashOfInput, hashedPassword) == 0;
        }

        // Métodos legacy (opcional): envuelven a los nuevos métodos usando username vacío
        public static string Generate(string password) => Generate(string.Empty, password);
        public static bool Validate(string password, string hashedPassword) => Validate(string.Empty, password, hashedPassword);
    }
}