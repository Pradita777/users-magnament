using System;
using User.Api.Core.Contratos;
using User.Api.Core.Password;

namespace User.Api.Core.Servicios
{
    public class ValidateUserBusiness
    {
        // Busca el usuario y compara la contraseña contra el hash almacenado.
        public ValidationState Process(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username))
                return ValidationState.NotFound;

            // Busca en el motor activo, sea memoria o archivos.
            var user = DataBase.Instance.Find(username);

            if (user is null)
                return ValidationState.NotFound;

            // El salt es el username TAL COMO SE GUARDÓ: si el cliente lo manda con
            // otra capitalización, hashear con su versión daría un hash distinto.
            return PasswordHash.Validate(user.Username, password, user.Password)
                ? ValidationState.Valid
                : ValidationState.InvalidPassword;
        }
    }
}
