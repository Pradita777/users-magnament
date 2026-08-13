using System;
using System.Collections.Generic;
using System.Linq;

namespace User.Api.Core.Contratos
{
    /// <summary>
    /// Representación pública de un usuario: la entidad SIN la contraseña.
    /// La entidad Dominio.User se sigue usando para guardar y validar, pero
    /// nunca sale hacia el cliente en las consultas.
    /// </summary>
    public sealed class UserDto
    {
        public Guid Id { get; init; }
        public string FirstName { get; init; } = string.Empty;
        public string LastName { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string Username { get; init; } = string.Empty;
        public DateTime Birthday { get; init; }

        public static UserDto From(Dominio.User user) => new()
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Username = user.Username,
            Birthday = user.Birthday
        };

        public static IEnumerable<UserDto> From(IEnumerable<Dominio.User> users) => users.Select(From);
    }
}
