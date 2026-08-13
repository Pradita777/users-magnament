using System;

namespace User.Api.Core.Contratos
{
    /// <summary>
    /// El username ya está en uso. Es un conflicto con el estado actual -> 409.
    /// </summary>
    public sealed class DuplicateUsernameException : InvalidOperationException
    {
        public DuplicateUsernameException(string username)
            : base($"Ya existe un usuario con el username '{username}'.")
        {
            Username = username;
        }

        public string Username { get; }
    }

    /// <summary>
    /// El username no sirve como identificador (vacío o con caracteres que no
    /// pueden formar un nombre de archivo). Es culpa del cliente -> 400.
    /// Antes ambos casos se colapsaban en un 409 que decía "¿username duplicado?".
    /// </summary>
    public sealed class InvalidUsernameException : InvalidOperationException
    {
        public InvalidUsernameException(string message) : base(message)
        {
        }
    }
}
